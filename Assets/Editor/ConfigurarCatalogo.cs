using System.Linq;
using UnityEditor;
using UnityEngine;

public static class ConfigurarCatalogo
{
    [MenuItem("Batera/Configurar Catalogo de Musicas")]
    public static void Configurar()
    {
        var musicas = AssetDatabase.FindAssets("t:MusicaCatalogoSO").Select(AssetDatabase.GUIDToAssetPath).Select(AssetDatabase.LoadAssetAtPath<MusicaCatalogoSO>).Where(m => m != null).ToArray();
        foreach (var m in musicas)
        {
            if (m.name != "SO_TheChain") continue;
            string p = "Assets/Musicas/TheChain/";
            if (!m.arquivoChartJson) m.arquivoChartJson = AssetDatabase.LoadAssetAtPath<TextAsset>(p + "the_chain_convertido.json");
            if (!m.audioCompleto) m.audioCompleto = AssetDatabase.LoadAssetAtPath<AudioClip>(p + "Fleetwood Mac - The Chain (Official Audio) - Fleetwood Mac.mp3");
            if (!m.audioSemBateria) m.audioSemBateria = AssetDatabase.LoadAssetAtPath<AudioClip>(p + "The Chain - Fleetwood Mac  No Drums (Drumless) - Drums.mp3");
            if (!m.capa) m.capa = AssetDatabase.LoadAllAssetsAtPath(p + "capathechain.jpg").OfType<Sprite>().FirstOrDefault();
            EditorUtility.SetDirty(m);
        }
        if (!AssetDatabase.IsValidFolder("Assets/Resources")) AssetDatabase.CreateFolder("Assets", "Resources");
        const string caminho = "Assets/Resources/CatalogoRegistro.asset";
        var registro = AssetDatabase.LoadAssetAtPath<CatalogoRegistro>(caminho);
        if (!registro) { registro = ScriptableObject.CreateInstance<CatalogoRegistro>(); AssetDatabase.CreateAsset(registro, caminho); }
        registro.musicas = musicas;
        EditorUtility.SetDirty(registro);
        AssetDatabase.SaveAssets();
        Debug.Log("Catalogo configurado: " + musicas.Length);
    }
    [MenuItem("Batera/Diagnosticar biblioteca")]
    public static void Diagnosticar()
    {
        if (Application.isPlaying && GerenciadorSessao.Instancia != null) { GerenciadorSessao.Instancia.DiagnosticarBiblioteca(); return; }
        foreach (var g in AssetDatabase.FindAssets("t:MusicaCatalogoSO"))
        {
            var so = AssetDatabase.LoadAssetAtPath<MusicaCatalogoSO>(AssetDatabase.GUIDToAssetPath(g));
            try { var m = so.CriarInstanciaCarregada(); Debug.Log($"{m.beatmap.titulo} | {m.beatmap.bpm} BPM | {m.beatmap.notas.Count} notas | completo: {m.audioCompleto != null} | drumless: {m.audioSemBateria != null} | Interna"); }
            catch (System.Exception e) { Debug.LogWarning(e.Message); }
        }
    }
}
