
using System;
using System.IO;
using UnityEditor;
using UnityEngine;

internal static class TestesMusicasExternas
{
    private const string MenuTeste =
        "Batera/Testes/Verificar músicas externas";

    [MenuItem("Batera/Abrir Pasta de Musicas")]
    private static void AbrirPasta()
    {
        string pasta = CarregadorMusicasExternas.Pasta;

        try
        {
            Directory.CreateDirectory(pasta);
            Debug.Log($"Pasta de músicas: {pasta}");
            EditorUtility.OpenWithDefaultApp(pasta);
        }
        catch (Exception erro)
        {
            Debug.LogError(
                $"Não foi possível abrir {pasta}: {erro.Message}"
            );
        }
    }

    [MenuItem(MenuTeste, true)]
    private static bool PodeTestar()
    {
        return !EditorApplication.isCompiling;
    }

    [MenuItem(MenuTeste)]
    private static void Verificar()
    {
        string pasta = CarregadorMusicasExternas.Pasta;

        try
        {
            Directory.CreateDirectory(pasta);

            string[] diretorios = Directory.GetDirectories(pasta);

            int total = 0;

            Debug.Log($"Pasta de músicas externas: {pasta}");

            foreach (string diretorio in diretorios)
            {
                string json = Path.Combine(
                    diretorio, "chart.json"
                );

                if (!File.Exists(json))
                {
                    Debug.LogWarning(
                        $"chart.json não encontrado: {diretorio}"
                    );

                    continue;
                }

                try
                {
                    BeatmapData mapa = BeatmapData.DeJson(
                        File.ReadAllText(json)
                    );

                    if (mapa == null ||
                        string.IsNullOrWhiteSpace(mapa.idUnico) ||
                        mapa.bpm <= 0)
                    {
                        Debug.LogWarning(
                            $"Mapa inválido: {diretorio}"
                        );

                        continue;
                    }

                    bool audioCompleto = ExisteAudio(
                        diretorio, "audio"
                    );

                    bool audioSemBateria = ExisteAudio(
                        diretorio, "drumless"
                    );

                    bool capa =
                        File.Exists(Path.Combine(diretorio, "cover.png")) ||
                        File.Exists(Path.Combine(diretorio, "cover.jpg"));

                    int notas = mapa.notas == null
                        ? 0
                        : mapa.notas.Count;

                    Debug.Log(
                        $"{mapa.titulo} — {mapa.artista}\n" +
                        $"ID: {mapa.idUnico}\n" +
                        $"BPM: {mapa.bpm}\n" +
                        $"Notas: {notas}\n" +
                        $"Offset: {mapa.offsetSegundos} s\n" +
                        $"Áudio completo: {audioCompleto}\n" +
                        $"Áudio sem bateria: {audioSemBateria}\n" +
                        $"Capa: {capa}\n" +
                        $"Pasta: {diretorio}"
                    );

                    total++;
                }
                catch (Exception erro)
                {
                    Debug.LogWarning(
                        $"Música ignorada: {diretorio}\n" +
                        erro.Message
                    );
                }
            }

            Debug.Log(
                $"Músicas externas: {diretorios.Length} pastas, " +
                $"{total} mapas válidos."
            );
        }
        catch (Exception erro)
        {
            Debug.LogError(
                $"Falha na busca de músicas externas: {erro.Message}"
            );
        }
    }

    private static bool ExisteAudio(string pasta, string nome)
    {
        string[] extensoes = { ".ogg", ".wav", ".mp3" };

        foreach (string extensao in extensoes)
        {
            if (File.Exists(
                Path.Combine(pasta, nome + extensao)))
            {
                return true;
            }
        }

        return false;
    }
}
