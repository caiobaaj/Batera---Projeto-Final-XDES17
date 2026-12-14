using System;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;

internal static class ExportadorPartituraAntiga
{
    private const string Menu = "Assets/Batera/Converter partitura antiga para JSON";

    [MenuItem(Menu, true)]
    private static bool PodeConverter() => Selection.activeObject is MapaMusica ||
        (Selection.activeObject is TextAsset &&
         Path.GetExtension(AssetDatabase.GetAssetPath(Selection.activeObject)).Equals(".txt", StringComparison.OrdinalIgnoreCase));

    [MenuItem(Menu)]
    private static void Converter()
    {
        var origem = Selection.activeObject;
        try
        {
            string destino = EditorUtility.SaveFilePanel("Criar JSON em um arquivo novo",
                Application.dataPath, origem.name + "_convertido", "json");
            if (string.IsNullOrEmpty(destino)) return;
            string id = Path.GetFileNameWithoutExtension(destino);
            BeatmapData mapa = origem is MapaMusica antigo
                ? ConversorPartituraAntiga.Converter(antigo, id)
                : ConversorPartituraAntiga.ImportarTxt(((TextAsset)origem).text, id, origem.name);
            string json = mapa.ParaJson();
            using (var arquivo = new FileStream(destino, FileMode.CreateNew, FileAccess.Write))
            using (var escritor = new StreamWriter(arquivo, new UTF8Encoding(false)))
                escritor.Write(json);
            AssetDatabase.Refresh();
            Debug.Log($"JSON criado: {destino} ({mapa.notas.Count} notas).");
        }
        catch (Exception erro)
        {
            Debug.LogError("Não foi possível exportar a partitura: " + erro.Message);
        }
    }
}
