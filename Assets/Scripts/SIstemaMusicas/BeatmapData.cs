using System;
using System.Collections.Generic;
using UnityEngine;

public enum TipoPecaBateria
{
    Kick,
    Snare,
    HighTom,
    LowTom,
    FloorTom,
    HiHat,
    HiHatPedal,
    Crash,
    Ride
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

    public double SegundosPorBeat => bpm > 0f ? 60.0 / bpm : 0.5;

    public double BeatParaSegundos(double beat)
    {
        return offsetSegundos + (beat * SegundosPorBeat);
    }

    public double SegundosParaBeat(double segundos)
    {
        return (segundos - offsetSegundos) / SegundosPorBeat;
    }

    public void OrdenarNotas()
    {
        notas.Sort((a, b) => a.beat.CompareTo(b.beat));
    }

    public string ParaJson(bool formatado = true)
    {
        OrdenarNotas();
        return JsonUtility.ToJson(this, formatado);
    }

    public static BeatmapData DeJson(string json)
    {
        if (string.IsNullOrWhiteSpace(json))
            return new BeatmapData();

        BeatmapData dados = JsonUtility.FromJson<BeatmapData>(json);
        if (dados.notas == null)
            dados.notas = new List<NotaBeatmap>();

        dados.OrdenarNotas();
        return dados;
    }
}