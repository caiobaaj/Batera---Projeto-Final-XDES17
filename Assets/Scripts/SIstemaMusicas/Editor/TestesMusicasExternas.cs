using System;
using System.IO;
using UnityEditor;
using UnityEngine;

internal static class TestesMusicasExternas
{
    private const string MenuTeste = "Batera/Testes/Verificar músicas externas";
    private static CarregadorMusicasExternas emTeste;

    [MenuItem("Batera/Abrir Pasta de Musicas")]
    private static void AbrirPasta()
    {
        string pasta = CarregadorMusicasExternas.PastaMusicas;
        try
        {
            Directory.CreateDirectory(pasta);
            Debug.Log($"Pasta de músicas: {pasta}");
            EditorUtility.OpenWithDefaultApp(pasta);
        }
        catch (Exception erro) { Debug.LogError($"Não foi possível abrir {pasta}: {erro.Message}"); }
    }

    [MenuItem(MenuTeste, true)]
    private static bool PodeTestar() => emTeste == null && !EditorApplication.isCompiling;

    [MenuItem(MenuTeste)]
    private static async void Verificar()
    {
        if (emTeste != null) return;
        Debug.Log($"Pasta de músicas: {CarregadorMusicasExternas.PastaMusicas}");
        try
        {
            using (var carregador = new CarregadorMusicasExternas())
            {
                emTeste = carregador;
                AssemblyReloadEvents.beforeAssemblyReload += Encerrar;
                EditorApplication.quitting += Encerrar;
                EditorApplication.playModeStateChanged += AoMudarModo;
                int total = 0;
                foreach (var entrada in carregador.Encontradas)
                {
                    try
                    {
                        var musica = await carregador.CarregarAsync(entrada);
                        var mapa = musica.beatmap;
                        Debug.Log($"{mapa.titulo} — {mapa.artista} | ID: {mapa.idUnico} | {mapa.bpm} BPM | " +
                            $"{mapa.notas.Count} notas | offset: {mapa.offsetSegundos:F3} s | " +
                            $"áudio: {musica.audioCompleto.length:F1} s | sem bateria: {musica.TemAudioSemBateria} | " +
                            $"capa: {musica.capa != null} | {entrada.Pasta}");
                        total++;
                    }
                    catch (OperationCanceledException) { return; }
                    catch (Exception erro) { Debug.LogWarning($"Música ignorada: {entrada.Pasta} — {erro.Message}"); }
                    finally { carregador.Liberar(entrada); }
                }
                Debug.Log($"Músicas externas: {carregador.Encontradas.Count} partituras encontradas, {total} carregadas.");
            }
        }
        catch (Exception erro) { Debug.LogError($"Falha na busca de músicas externas: {erro.Message}"); }
        finally
        {
            AssemblyReloadEvents.beforeAssemblyReload -= Encerrar;
            EditorApplication.quitting -= Encerrar;
            EditorApplication.playModeStateChanged -= AoMudarModo;
            emTeste = null;
        }
    }

    private static void AoMudarModo(PlayModeStateChange estado)
    {
        if (estado == PlayModeStateChange.ExitingEditMode || estado == PlayModeStateChange.ExitingPlayMode) Encerrar();
    }

    private static void Encerrar() => emTeste?.Dispose();
}
