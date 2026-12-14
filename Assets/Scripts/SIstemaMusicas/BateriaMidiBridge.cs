using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using Minis;
using TMPro;

public class BateriaMidiBridge : MonoBehaviour
{
    public static BateriaMidiBridge Instancia { get; private set; }

    public static event Action<int, float> OnNotaMidiRecebida;
    public static bool PedalHiHatCC4Pressionado { get; private set; }

    [Header("Configuração MIDI")]
    [Tooltip("Deixe DESMARCADO para baterias que já enviam notas separadas (46 aberto / 42 fechado)")]
    [SerializeField] private bool usarPedalHiHatPorCC4 = false;
    [SerializeField] private int numeroControlPedalHiHat = 4;
    [Range(0.1f, 0.9f)]
    [SerializeField] private float limiarPedalCC4Fechado = 0.5f;

    [Header("Correção do Prato Ride (Sensibilidade + Anti-Interferência)")]
    [SerializeField] private bool ativarCorrecaoRide = true;
    [SerializeField] private int notaMidiRide = 51;
    [Range(0.005f, 0.2f)]
    [SerializeField] private float velocityMinimaRide = 0.01f;
    [SerializeField] private float ganhoVelocityRide = 6.0f;
    [Range(0.2f, 1f)]
    [SerializeField] private float velocityPisoRide = 0.65f;
    [SerializeField] private int[] notasCrosstalkDoRide = new int[] { 43, 47, 49 };
    [SerializeField] private float janelaAntiCrosstalkRideSegundos = 0.06f;
    [Range(0.1f, 1.05f)]
    [SerializeField] private float limiarIgnorarCrosstalk = 0.80f;

    [Header("Diagnóstico")]
    [SerializeField] private bool mostrarLogsNoConsole = true;
    [SerializeField] private TMP_Text textoDebugUltimaNota;

    private readonly HashSet<MidiDevice> _dispositivosConectados = new HashSet<MidiDevice>();
    private readonly ConcurrentQueue<(int nota, float velocity)> _filaNotas = new ConcurrentQueue<(int, float)>();
    private readonly ConcurrentQueue<(int cc, float valor)> _filaCC = new ConcurrentQueue<(int, float)>();
    private readonly List<(int nota, float velocity)> _loteFrameAtual = new List<(int, float)>(16);

    private double _ultimoTempoRideDSP = -10.0;

    private void Awake()
    {
        PedalHiHatCC4Pressionado = false;

        if (Instancia != null && Instancia != this)
        {
            Destroy(gameObject);
            return;
        }
        Instancia = this;
    }

    private void OnEnable()
    {
        PedalHiHatCC4Pressionado = false;

        foreach (var device in InputSystem.devices)
        {
            if (device is MidiDevice midi)
                ConectarDispositivo(midi);
        }

        InputSystem.onDeviceChange += OnDeviceChange;
    }

    private void OnDisable()
    {
        PedalHiHatCC4Pressionado = false;
        InputSystem.onDeviceChange -= OnDeviceChange;

        foreach (var midi in _dispositivosConectados)
        {
            if (midi != null)
            {
                midi.onWillNoteOn -= AoReceberNoteOn;
                midi.onWillControlChange -= AoReceberControlChange;
            }
        }
        _dispositivosConectados.Clear();
    }

    private void OnDeviceChange(InputDevice device, InputDeviceChange change)
    {
        if (device is not MidiDevice midi) return;

        if (change == InputDeviceChange.Added || change == InputDeviceChange.Reconnected)
        {
            ConectarDispositivo(midi);
        }
        else if (change == InputDeviceChange.Removed || change == InputDeviceChange.Disconnected)
        {
            if (_dispositivosConectados.Remove(midi))
            {
                midi.onWillNoteOn -= AoReceberNoteOn;
                midi.onWillControlChange -= AoReceberControlChange;
            }
        }
    }

    private void ConectarDispositivo(MidiDevice midi)
    {
        if (midi == null || !_dispositivosConectados.Add(midi)) return;

        midi.onWillNoteOn += AoReceberNoteOn;
        midi.onWillControlChange += AoReceberControlChange;

        if (mostrarLogsNoConsole)
            Debug.Log($"[MIDI] Bateria conectada: {midi.description.product} (Canal {midi.channel + 1})");
    }

    private void AoReceberNoteOn(MidiNoteControl note, float velocity)
    {
        if (velocity <= 0f) return;
        _filaNotas.Enqueue((note.noteNumber, velocity));
    }

    private void AoReceberControlChange(MidiValueControl control, float value)
    {
        if (!usarPedalHiHatPorCC4) return;
        _filaCC.Enqueue((control.controlNumber, value));
    }

    private bool EhNotaCrosstalkDoRide(int nota)
    {
        if (notasCrosstalkDoRide == null) return false;
        for (int i = 0; i < notasCrosstalkDoRide.Length; i++)
        {
            if (notasCrosstalkDoRide[i] == nota) return true;
        }
        return false;
    }

    private void Update()
    {
        if (!usarPedalHiHatPorCC4 || numeroControlPedalHiHat < 0)
        {
            PedalHiHatCC4Pressionado = false;
            while (_filaCC.TryDequeue(out _)) { }
        }
        else
        {
            while (_filaCC.TryDequeue(out var ccEvent))
            {
                if (ccEvent.cc == numeroControlPedalHiHat)
                    PedalHiHatCC4Pressionado = ccEvent.valor >= limiarPedalCC4Fechado;
            }
        }

        _loteFrameAtual.Clear();
        while (_filaNotas.TryDequeue(out var notaEvent))
        {
            _loteFrameAtual.Add(notaEvent);
        }

        if (_loteFrameAtual.Count == 0) return;

        double agoraDSP = AudioSettings.dspTime;

        if (ativarCorrecaoRide)
        {
            for (int i = 0; i < _loteFrameAtual.Count; i++)
            {
                if (_loteFrameAtual[i].nota == notaMidiRide && _loteFrameAtual[i].velocity >= velocityMinimaRide)
                {
                    _ultimoTempoRideDSP = agoraDSP;
                    break;
                }
            }
        }

        bool dentroJanelaCrosstalkRide = ativarCorrecaoRide && (agoraDSP - _ultimoTempoRideDSP <= janelaAntiCrosstalkRideSegundos);

        for (int i = 0; i < _loteFrameAtual.Count; i++)
        {
            int nota = _loteFrameAtual[i].nota;
            float velocity = _loteFrameAtual[i].velocity;

            if (ativarCorrecaoRide)
            {
                if (nota == notaMidiRide)
                {
                    if (velocity < velocityMinimaRide) continue;
                    velocity = Mathf.Clamp01(Mathf.Max(velocity * ganhoVelocityRide, velocityPisoRide));
                }
                else if (dentroJanelaCrosstalkRide && EhNotaCrosstalkDoRide(nota) && velocity < limiarIgnorarCrosstalk)
                {
                    if (mostrarLogsNoConsole)
                        Debug.Log($"[MIDI] Crosstalk bloqueado (Ride): Nota {nota} | Vel: {velocity:F2}");
                    continue;
                }
            }

            if (mostrarLogsNoConsole)
                Debug.Log($"[MIDI] Nota: {nota} | Força (Velocity): {velocity:F2}");

            if (textoDebugUltimaNota != null)
                textoDebugUltimaNota.text = $"MIDI Nota: {nota} (Vel: {velocity:F2})";

            OnNotaMidiRecebida?.Invoke(nota, velocity);
        }
    }
}