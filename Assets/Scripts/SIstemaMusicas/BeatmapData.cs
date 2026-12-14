using System;
using System.Collections.Generic;
using UnityEngine;

public enum TipoPecaBateria
{
    Kick = 0,
    Snare = 1,
    HighTom = 2,
    LowTom = 3,
    FloorTom = 4,
    HiHat = 5,
    HiHatPedal = 6,
    Crash = 7,
    Ride = 8
}

[Serializable]
public class NotaBeatmap
{
    public double beat;
    public TipoPecaBateria peca;
    [Tooltip("Usado apenas quando peca == HiHat")]
    public bool exigePedalSegurado;
}

[Serializable]
public class BeatmapData
{
    public string idUnico;
    public string titulo = "Nova Música";
    public string artista = "Desconhecido";
    public float bpm = 120f;
    [Tooltip("Atraso em segundos até a batida 0 (beat 0) da música começar")]
    public double offsetSegundos = 0.0;
    public int subdivisaoPadrao = 4; // 4 = semicolcheias (1/4 de beat)
    public List<NotaBeatmap> notas = new List<NotaBeatmap>();

    public double SegundosPorBeat
    {
        get
        {
            if (!Finito(bpm) || bpm <= 0)
                throw new FormatException("O BPM deve ser finito e maior que zero.");
            return 60.0 / bpm;
        }
    }

    private static bool Finito(double valor) => !double.IsNaN(valor) && !double.IsInfinity(valor);

    private static double TempoFinito(double valor)
    {
        if (!Finito(valor))
            throw new FormatException("Beat, segundos e offset devem produzir um tempo finito.");
        return valor;
    }

    public double BeatParaSegundos(double beat)
    {
        return TempoFinito(offsetSegundos + beat * SegundosPorBeat);
    }

    public double SegundosParaBeat(double segundos)
    {
        return TempoFinito((segundos - offsetSegundos) / SegundosPorBeat);
    }

    public void OrdenarNotas()
    {
        ValidarNotas();
        notas.Sort((a, b) => a.beat != b.beat ? a.beat.CompareTo(b.beat) : a.peca.CompareTo(b.peca));
    }

    public void Validar()
    {
        ValidarMetadados();
        ValidarNotas();
    }

    private void ValidarMetadados()
    {
        if (string.IsNullOrWhiteSpace(idUnico) || idUnico != idUnico.Trim() ||
            idUnico == "." || idUnico == ".." || idUnico.IndexOfAny("/\\:*?\"<>|".ToCharArray()) >= 0 ||
            Array.Exists(idUnico.ToCharArray(), char.IsControl))
            throw new FormatException("idUnico vazio ou com caracteres inválidos.");
        _ = SegundosPorBeat;
        if (!Finito(offsetSegundos))
            throw new FormatException("offsetSegundos deve ser finito.");
        if (subdivisaoPadrao <= 0)
            throw new FormatException("subdivisaoPadrao deve ser um inteiro positivo.");
        if (titulo == null || artista == null)
            throw new FormatException("Título e artista devem ser textos.");
    }

    private void ValidarNotas()
    {
        if (notas == null)
            throw new FormatException("A lista de notas não pode ser nula.");
        var posicoes = new Dictionary<(double, TipoPecaBateria), bool>();
        for (int i = 0; i < notas.Count; i++)
        {
            NotaBeatmap nota = notas[i];
            if (nota == null || !Finito(nota.beat) || nota.beat < 0)
                throw new FormatException($"Nota {i}: nota nula ou beat inválido.");
            if (!Enum.IsDefined(typeof(TipoPecaBateria), nota.peca))
                throw new FormatException($"Nota {i}: peça inexistente.");
            if (nota.exigePedalSegurado && nota.peca != TipoPecaBateria.HiHat)
                throw new FormatException($"Nota {i}: somente o HiHat admite pedal segurado.");
            var chave = (nota.beat, nota.peca);
            if (posicoes.TryGetValue(chave, out bool pedal))
            {
                string problema = pedal == nota.exigePedalSegurado ? "nota duplicada" : "conflito de HiHat aberto e fechado";
                throw new FormatException($"Beat {nota.beat}, {nota.peca}: {problema}.");
            }
            posicoes.Add(chave, nota.exigePedalSegurado);
        }
    }

    public string ParaJson(bool formatado = true)
    {
        Preparar();
        return JsonUtility.ToJson(this, formatado);
    }

    internal void Preparar()
    {
        ValidarMetadados();
        OrdenarNotas();
    }

    public static BeatmapData DeJson(string json) => DeJson(json, null);

    internal static BeatmapData DeJson(string json, string idPadrao)
    {
        BeatmapData dados = LeitorJsonBeatmap.Ler(json);
        // Assets antigos do catálogo podem obter a identidade pelo nome do próprio asset.
        if (string.IsNullOrWhiteSpace(dados.idUnico)) dados.idUnico = idPadrao;
        dados.Preparar();
        return dados;
    }
}
