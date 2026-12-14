using System;
using System.IO;
using UnityEngine;

public static class InstaladorMusicasInternas
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    public static void Instalar()
    {
        string origem = Path.Combine(Application.streamingAssetsPath, "Musicas");
        string destino = Path.Combine(Application.persistentDataPath, "Musicas");
        if (!Directory.Exists(origem)) return;
        try { Copiar(origem, destino); }
        catch (Exception e) { Debug.LogError("[Batera] " + e.Message); }
    }

    private static void Copiar(string origem, string destino)
    {
        Directory.CreateDirectory(destino);
        foreach (string arquivo in Directory.GetFiles(origem))
        {
            if (arquivo.EndsWith(".meta", StringComparison.OrdinalIgnoreCase)) continue;
            string alvo = Path.Combine(destino, Path.GetFileName(arquivo));
            if (!File.Exists(alvo)) File.Copy(arquivo, alvo);
        }
        foreach (string pasta in Directory.GetDirectories(origem))
            Copiar(pasta, Path.Combine(destino, Path.GetFileName(pasta)));
    }
}
