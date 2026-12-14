using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using TMPro;

[RequireComponent(typeof(AudioSource))]
public class PecaBateria : MonoBehaviour
{
    public static float VolumeGlobalBateria = 1f;

    [Header("Precisão em segundos")]
    [SerializeField] private float folgaTempoPerfeito = 0.05f;
    [SerializeField] private float folgaTempoBom = 0.10f;
    [SerializeField] private float folgaTempoRuim = 0.15f;

    [Header("Input Principal (Teclado)")]
    [SerializeField] private InputActionReference acaoToque;

    [Header("Bateria Eletrônica Física (MIDI / Minis)")]
    [Tooltip("Números das notas MIDI deste pad (ex: Caixa = 38; Hi-Hat Aberto = 46; Bumbo = 36)")]
    [SerializeField] private int[] notasMidiPadrao;
    [Tooltip("Apenas para o Hi-Hat: notas MIDI disparadas quando o pedal está pisado (ex: 42 = Closed Hi-Hat)")]
    [SerializeField] private int[] notasMidiComPedal;
    [Tooltip("Opcional (apenas Hi-Hat): coloque 44 para pisar no pedal cortar o som do chimbal aberto")]
    [SerializeField] private int notaMidiChokePedal = -1;
    [Range(0.01f, 0.5f)]
    [Tooltip("Ignora batidas muito fracas causadas por vibração do rack (crosstalk)")]
    [SerializeField] private float velocidadeMinimaMidi = 0.08f;
    [Tooltip("Tempo mínimo em segundos entre duas batidas no mesmo pad (evita repique duplo)")]
    [SerializeField] private float cooldownMinimoToque = 0.035f;
    [SerializeField] private bool usarVelocidadeMidiNoVolume = true;
    [Range(0.1f, 1f)]
    [SerializeField] private float volumeMinimoDinamico = 0.4f;

    [Header("Indicadores Visuais de Teclas (Prefab Base)")]
    [Tooltip("Deixe DESMARCADO para esconder os quadrados de teclas na gameplay com bateria física")]
    [SerializeField] private bool exibirIndicadoresDeTeclas = false;
    [SerializeField] private GameObject teclaVisual1;
    [SerializeField] private TMP_Text textoTecla1;
    [SerializeField] private GameObject teclaVisual2;
    [SerializeField] private TMP_Text textoTecla2;

    [Header("Visual (Objeto PLAY)")]
    [SerializeField] private SpriteRenderer spritePlay;
    [SerializeField] private float tempoPiscada = 0.08f;
    private Color _corOriginal;

    [Header("Cores de Feedback por Precisão")]
    [SerializeField] private Color corToqueLivre = new Color(0.86f, 0.08f, 0.24f, 1f);
    [SerializeField] private Color corPerfeito = Color.cyan;
    [SerializeField] private Color corBom = Color.green;
    [SerializeField] private Color corRuim = Color.yellow;
    [SerializeField] private Color corMiss = Color.red;

    [Header("Sistema de Auréola")]
    [SerializeField] private AureolaController prefabAureola;
    [SerializeField] private Sprite spriteAureolaEspecifico;
    [SerializeField] private int tamanhoPoolAureolas = 8;
    [SerializeField] private bool mostrarLogsNoConsole = true;

    [Header("Áudio Principal")]
    [SerializeField] private AudioClip somPadrao;
    [SerializeField] private float pitchMin = 0.89f;
    [SerializeField] private float pitchMax = 0.91f;

    [Header("Modificador de Pedal (Apenas para o Hi-Hat)")]
    [SerializeField] private InputActionReference acaoModificadorPedal;
    [SerializeField] private AudioClip somComPedalPressionado;
    [SerializeField] private bool cortarSomAbertoAoPisarNoPedal = true;
    [SerializeField] private GameObject objetoAvisoSegurarPedal;

    private AudioSource _audioSource;
    private Coroutine _rotinaPiscar;
    private WaitForSeconds _esperaPiscada;
    private bool _ultimoSomFoiAberto;
    private double _ultimoTempoToqueDSP = -10.0;

    private readonly Queue<AureolaController> _filaAureolasAtivas = new Queue<AureolaController>();
    private readonly Queue<AureolaController> _poolAureolasInativas = new Queue<AureolaController>();

    private bool UsaModificadorTeclado => acaoModificadorPedal != null && acaoModificadorPedal.action != null;
    private bool UsaModificadorDePedal => UsaModificadorTeclado || (notasMidiComPedal != null && notasMidiComPedal.Length > 0);

    private void Awake()
    {
        _audioSource = GetComponent<AudioSource>();
        _audioSource.playOnAwake = false;
        _esperaPiscada = new WaitForSeconds(tempoPiscada);

        corToqueLivre.a = 1f;
        corPerfeito.a = 1f;
        corBom.a = 1f;
        corRuim.a = 1f;
        corMiss.a = 1f;

        if (spritePlay == null)
        {
            Transform filhoPlay = transform.Find("PLAY");
            if (filhoPlay != null)
                spritePlay = filhoPlay.GetComponent<SpriteRenderer>();
        }

        if (spritePlay != null)
            _corOriginal = spritePlay.color;

        if (objetoAvisoSegurarPedal != null)
            objetoAvisoSegurarPedal.SetActive(false);

        AtualizarIndicadoresDeTeclas();
        InicializarPool();
    }

    private void AtualizarIndicadoresDeTeclas()
    {
        if (teclaVisual1 == null && teclaVisual2 == null) return;

        if (!exibirIndicadoresDeTeclas || acaoToque == null || acaoToque.action == null)
        {
            if (teclaVisual1 != null) teclaVisual1.SetActive(false);
            if (teclaVisual2 != null) teclaVisual2.SetActive(false);
            return;
        }

        var bindings = acaoToque.action.bindings;
        List<string> nomesTeclas = new List<string>();

        for (int i = 0; i < bindings.Count; i++)
        {
            if (bindings[i].isComposite) continue;

            string nomeBruto = acaoToque.action.GetBindingDisplayString(i, InputBinding.DisplayStringOptions.DontIncludeInteractions);
            if (!string.IsNullOrWhiteSpace(nomeBruto))
                nomesTeclas.Add(FormatarNomeCurtoTecla(nomeBruto));
        }

        if (nomesTeclas.Count >= 1)
        {
            if (teclaVisual1 != null) teclaVisual1.SetActive(true);
            if (textoTecla1 != null) textoTecla1.text = nomesTeclas[0];
        }
        else if (teclaVisual1 != null)
        {
            teclaVisual1.SetActive(false);
        }

        if (nomesTeclas.Count >= 2)
        {
            if (teclaVisual2 != null) teclaVisual2.SetActive(true);
            if (textoTecla2 != null) textoTecla2.text = nomesTeclas[1];
        }
        else if (teclaVisual2 != null)
        {
            teclaVisual2.SetActive(false);
        }
    }

    private string FormatarNomeCurtoTecla(string nomeOriginal)
    {
        string upper = nomeOriginal.Trim().ToUpperInvariant();
        switch (upper)
        {
            case "SPACE": return "ESP";
            case "LEFT SHIFT":
            case "LSHIFT":
            case "SHIFT": return "SHIFT";
            case "LEFT ALT":
            case "LALT":
            case "ALT": return "ALT";
            case "BACKSLASH": return "\\";
            case "LEFT BRACKET": return "[";
            case "RIGHT BRACKET": return "]";
            default: return upper;
        }
    }

    private void InicializarPool()
    {
        if (prefabAureola == null || spritePlay == null) return;

        for (int i = 0; i < tamanhoPoolAureolas; i++)
        {
            AureolaController aureola = Instantiate(prefabAureola, spritePlay.transform);
            aureola.ConfigurarPool(this, spritePlay, spriteAureolaEspecifico);
            _poolAureolasInativas.Enqueue(aureola);
        }
    }

    private void OnEnable()
    {
        BateriaMidiBridge.OnNotaMidiRecebida += OnNotaMidiRecebida;

        if (acaoToque != null && acaoToque.action != null)
        {
            acaoToque.action.Enable();
            acaoToque.action.performed += OnToquePerformed;
        }

        if (acaoModificadorPedal != null && acaoModificadorPedal.action != null)
        {
            acaoModificadorPedal.action.Enable();
            acaoModificadorPedal.action.performed += OnPedalModificadorPerformed;
        }
    }

    private void OnDisable()
    {
        BateriaMidiBridge.OnNotaMidiRecebida -= OnNotaMidiRecebida;

        if (acaoToque != null && acaoToque.action != null)
            acaoToque.action.performed -= OnToquePerformed;

        if (acaoModificadorPedal != null && acaoModificadorPedal.action != null)
            acaoModificadorPedal.action.performed -= OnPedalModificadorPerformed;
    }

    private void OnNotaMidiRecebida(int notaMidi, float velocity)
    {
        if (velocity < velocidadeMinimaMidi) return;

        // Pisar no pedal físico (ex: nota 44) corta o chimbal aberto que estiver ressoando
        if (notaMidiChokePedal >= 0 && notaMidi == notaMidiChokePedal)
        {
            if (cortarSomAbertoAoPisarNoPedal && _ultimoSomFoiAberto && _audioSource.isPlaying)
                _audioSource.Stop();
            return;
        }

        bool correspondeComPedal = ContemNota(notasMidiComPedal, notaMidi);
        bool correspondePadrao = ContemNota(notasMidiPadrao, notaMidi);

        if (!correspondeComPedal && !correspondePadrao) return;

        double agoraDSP = AudioSettings.dspTime;
        if (agoraDSP - _ultimoTempoToqueDSP < cooldownMinimoToque) return;
        _ultimoTempoToqueDSP = agoraDSP;

        // Se o pad usa notas distintas para aberto (46) e fechado (42), força o estado exato pela nota MIDI
        bool? forcarPedal = null;
        if (correspondeComPedal)
            forcarPedal = true;
        else if (correspondePadrao && notasMidiComPedal != null && notasMidiComPedal.Length > 0)
            forcarPedal = false;

        ProcessarToque(forcarPedal, velocity);
    }

    private bool ContemNota(int[] lista, int notaAlvo)
    {
        if (lista == null || lista.Length == 0) return false;
        for (int i = 0; i < lista.Length; i++)
        {
            if (lista[i] == notaAlvo) return true;
        }
        return false;
    }

    public void CriarAureola(double tempoAlvoDSP, float tempoAntecedencia, bool exigePedalSegurado = false)
    {
        if (prefabAureola == null || spritePlay == null) return;

        AureolaController novaAureola;
        if (_poolAureolasInativas.Count > 0)
        {
            novaAureola = _poolAureolasInativas.Dequeue();
        }
        else
        {
            novaAureola = Instantiate(prefabAureola, spritePlay.transform);
            novaAureola.ConfigurarPool(this, spritePlay, spriteAureolaEspecifico);
        }

        bool destacarHiHatAberto = UsaModificadorDePedal && !exigePedalSegurado;

        novaAureola.AtivarNota(tempoAlvoDSP, tempoAntecedencia, exigePedalSegurado, destacarHiHatAberto);
        _filaAureolasAtivas.Enqueue(novaAureola);

        AtualizarAvisoVisualDoPedal();
    }

    public void NotificarMissPorTempo(AureolaController aureolaExpirada)
    {
        if (_filaAureolasAtivas.Count > 0 && _filaAureolasAtivas.Peek() == aureolaExpirada)
            _filaAureolasAtivas.Dequeue();

        aureolaExpirada.DesativarNota();
        _poolAureolasInativas.Enqueue(aureolaExpirada);

        AtualizarAvisoVisualDoPedal();

        if (mostrarLogsNoConsole)
            Debug.Log($"[{gameObject.name}] MISS!");

        if (GameplayHUDController.Instancia != null)
            GameplayHUDController.Instancia.RegistrarResultado(ResultadoToque.Miss);

        PiscarCor(corMiss);
    }

    public void LimparAureolasAtivas()
    {
        while (_filaAureolasAtivas.Count > 0)
        {
            AureolaController aureola = _filaAureolasAtivas.Dequeue();
            aureola.DesativarNota();
            _poolAureolasInativas.Enqueue(aureola);
        }

        if (objetoAvisoSegurarPedal != null)
            objetoAvisoSegurarPedal.SetActive(false);

        if (_rotinaPiscar != null)
        {
            StopCoroutine(_rotinaPiscar);
            _rotinaPiscar = null;
        }

        if (spritePlay != null)
            spritePlay.color = _corOriginal;
    }

    private void AtualizarAvisoVisualDoPedal()
    {
        if (objetoAvisoSegurarPedal == null) return;

        bool deveSegurarPedalAgora = _filaAureolasAtivas.Count > 0 && _filaAureolasAtivas.Peek().ExigePedalSegurado;
        objetoAvisoSegurarPedal.SetActive(deveSegurarPedalAgora);
    }

    private void OnToquePerformed(InputAction.CallbackContext context)
    {
        if (!context.control.IsPressed()) return;
        ProcessarToque(null, 1f);
    }

    private bool VerificarPedalTecladoPressionado()
    {
        if (!UsaModificadorTeclado) return false;

        var controls = acaoModificadorPedal.action.controls;
        for (int i = 0; i < controls.Count; i++)
        {
            if (controls[i] is KeyControl tecla && tecla.isPressed)
                return true;
        }
        return false;
    }

    private void ProcessarToque(bool? forcarPedalMidi, float intensidade)
    {
        bool tecladoSegurado = VerificarPedalTecladoPressionado();
        bool pedalSegurado = false;

        if (forcarPedalMidi.HasValue)
        {
            pedalSegurado = forcarPedalMidi.Value;
        }
        else if (UsaModificadorDePedal)
        {
            pedalSegurado = tecladoSegurado || BateriaMidiBridge.PedalHiHatCC4Pressionado;
        }

        AudioClip clipParaTocar = (pedalSegurado && somComPedalPressionado != null)
            ? somComPedalPressionado
            : somPadrao;

        if (UsaModificadorDePedal && mostrarLogsNoConsole)
        {
            Debug.Log($"[{gameObject.name}] Pedal={pedalSegurado} (ForcadoMIDI={forcarPedalMidi}, Tecla={tecladoSegurado}, CC4={BateriaMidiBridge.PedalHiHatCC4Pressionado}) | Som={(clipParaTocar != null ? clipParaTocar.name : "NULO")}");
        }

        if (pedalSegurado && cortarSomAbertoAoPisarNoPedal && _ultimoSomFoiAberto && _audioSource.isPlaying)
            _audioSource.Stop();

        _ultimoSomFoiAberto = !pedalSegurado;

        TocarSom(clipParaTocar, intensidade);
        Color corFeedback = AvaliarPrecisaoToque(pedalSegurado);
        PiscarCor(corFeedback);
    }

    private Color AvaliarPrecisaoToque(bool pedalEstavaSegurado)
    {
        if (_filaAureolasAtivas.Count == 0)
            return corToqueLivre;

        AureolaController notaMaisAntiga = _filaAureolasAtivas.Peek();

        double tempoAtual = MusicaController.Instancia != null
            ? MusicaController.Instancia.TempoReferenciaAtual
            : AudioSettings.dspTime;

        double diferenca = Math.Abs(tempoAtual - notaMaisAntiga.TempoAlvo);

        if (diferenca > folgaTempoRuim)
            return corToqueLivre;

        _filaAureolasAtivas.Dequeue();
        notaMaisAntiga.DesativarNota();
        _poolAureolasInativas.Enqueue(notaMaisAntiga);

        AtualizarAvisoVisualDoPedal();

        if (UsaModificadorDePedal && pedalEstavaSegurado != notaMaisAntiga.ExigePedalSegurado)
        {
            if (mostrarLogsNoConsole) Debug.Log($"[{gameObject.name}] PEDAL INCORRETO -> RUIM");
            GameplayHUDController.Instancia?.RegistrarResultado(ResultadoToque.Ruim);
            return corRuim;
        }

        if (diferenca <= folgaTempoPerfeito)
        {
            if (mostrarLogsNoConsole) Debug.Log($"[{gameObject.name}] PERFEITO! ({diferenca * 1000.0:F0}ms)");
            GameplayHUDController.Instancia?.RegistrarResultado(ResultadoToque.Perfeito);
            return corPerfeito;
        }

        if (diferenca <= folgaTempoBom)
        {
            if (mostrarLogsNoConsole) Debug.Log($"[{gameObject.name}] BOM! ({diferenca * 1000.0:F0}ms)");
            GameplayHUDController.Instancia?.RegistrarResultado(ResultadoToque.Bom);
            return corBom;
        }

        if (mostrarLogsNoConsole) Debug.Log($"[{gameObject.name}] RUIM! ({diferenca * 1000.0:F0}ms)");
        GameplayHUDController.Instancia?.RegistrarResultado(ResultadoToque.Ruim);
        return corRuim;
    }

    private void OnPedalModificadorPerformed(InputAction.CallbackContext context)
    {
        if (!context.control.IsPressed()) return;

        if (cortarSomAbertoAoPisarNoPedal && _ultimoSomFoiAberto && _audioSource.isPlaying)
            _audioSource.Stop();
    }

    private void TocarSom(AudioClip som, float intensidade)
    {
        if (som == null) return;

        float fatorDinamico = usarVelocidadeMidiNoVolume
            ? Mathf.Lerp(volumeMinimoDinamico, 1f, Mathf.Clamp01(intensidade))
            : 1f;

        float volumeFinal = Mathf.Clamp01(VolumeGlobalBateria * fatorDinamico);
        _audioSource.pitch = UnityEngine.Random.Range(pitchMin, pitchMax);
        _audioSource.PlayOneShot(som, volumeFinal);
    }

    private void PiscarCor(Color corParaPiscar)
    {
        if (spritePlay == null) return;

        if (_rotinaPiscar != null)
            StopCoroutine(_rotinaPiscar);

        _rotinaPiscar = StartCoroutine(CorPiscar(corParaPiscar));
    }

    private IEnumerator CorPiscar(Color corAlvo)
    {
        spritePlay.color = corAlvo;
        yield return _esperaPiscada;
        spritePlay.color = _corOriginal;
        _rotinaPiscar = null;
    }
}