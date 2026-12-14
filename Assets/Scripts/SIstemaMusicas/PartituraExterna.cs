using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

// A descoberta lê apenas o chart e os nomes dos arquivos, nunca os bytes da mídia.
public sealed class PartituraExterna
{
    public string Pasta { get; }
    public BeatmapData Mapa { get; }
    public string AudioCompleto { get; }
    public string AudioSemBateria { get; }
    public string Capa { get; }

    private PartituraExterna(string pasta)
    {
        Pasta = pasta;
        string[] arquivos = Directory.GetFiles(pasta);
        string chart = Encontrar(arquivos, "chart", ".json") ?? throw new FileNotFoundException("Falta chart.json.");
        AudioCompleto = Encontrar(arquivos, "audio_completo", ".mp3", ".wav", ".ogg")
            ?? throw new FileNotFoundException("Falta audio_completo em MP3, WAV ou OGG.");
        AudioSemBateria = Encontrar(arquivos, "audio_sem_bateria", ".mp3", ".wav", ".ogg");
        Capa = Encontrar(arquivos, "capa", ".png", ".jpg", ".jpeg");
        Mapa = BeatmapData.DeJson(File.ReadAllText(chart));
    }

    private static string Encontrar(string[] arquivos, string nome, params string[] extensoes)
    {
        foreach (string extensao in extensoes)
        {
            string esperado = nome + extensao;
            foreach (string arquivo in arquivos)
                if (string.Equals(Path.GetFileName(arquivo), esperado, StringComparison.OrdinalIgnoreCase))
                    return arquivo;
        }
        return null;
    }

    internal static List<PartituraExterna> Descobrir(string raiz, Action<string> avisar)
    {
        Directory.CreateDirectory(raiz);
        string[] pastas = Directory.GetDirectories(raiz);
        Array.Sort(pastas, StringComparer.Ordinal);
        var encontradas = new List<PartituraExterna>();
        var ids = new HashSet<string>(StringComparer.Ordinal);
        foreach (string pasta in pastas)
        {
            try
            {
                var entrada = new PartituraExterna(pasta);
                if (!ids.Add(entrada.Mapa.idUnico))
                    throw new FormatException($"ID repetido: {entrada.Mapa.idUnico}.");
                encontradas.Add(entrada);
            }
            catch (Exception erro) when (erro is IOException || erro is UnauthorizedAccessException || erro is FormatException)
            {
                avisar($"Pasta ignorada: {pasta} — {erro.Message}");
            }
        }
        return encontradas;
    }

    internal static AudioType TipoAudio(string caminho)
    {
        switch (Path.GetExtension(caminho).ToLowerInvariant())
        {
            case ".mp3": return AudioType.MPEG;
            case ".wav": return AudioType.WAV;
            case ".ogg": return AudioType.OGGVORBIS;
            default: throw new FormatException($"Formato de áudio desconhecido: {caminho}");
        }
    }

    internal static string UriLocal(string caminho)
    {
        string absoluto = Path.GetFullPath(caminho);
        string raiz = Path.GetPathRoot(absoluto);
        string[] partes = absoluto.Substring(raiz.Length).Split(Path.DirectorySeparatorChar);
        string relativo = string.Join("/", Array.ConvertAll(partes, Uri.EscapeDataString));
        string uriRaiz = new Uri(raiz.TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar).AbsoluteUri;
        return uriRaiz + (uriRaiz.EndsWith("/") ? "" : "/") + relativo;
    }
}
