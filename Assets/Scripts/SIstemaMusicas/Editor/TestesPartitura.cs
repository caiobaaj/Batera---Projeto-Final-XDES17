using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

public static class TestesPartitura
{
    private static void Conferir(bool condicao, string caso)
    {
        if (!condicao) throw new Exception("Falha no teste: " + caso);
    }

    private static void DeveRejeitar(Action acao, string caso)
    {
        try { acao(); }
        catch (FormatException) { return; }
        throw new Exception("Entrada inválida aceita: " + caso);
    }

    public static void TestarLogica(string exemplo, string existente)
    {
        BeatmapData mapa = BeatmapData.DeJson(exemplo);
        Conferir(mapa.notas.Count == 10 && mapa.notas.Select(n => n.peca).Distinct().Count() == 9, "peças do exemplo");
        Conferir(BeatmapData.DeJson(existente).idUnico == "the_chain", "JSON existente");
        mapa.offsetSegundos = -0.25;
        Conferir(mapa.BeatParaSegundos(1.5) == 0.5 && mapa.SegundosParaBeat(0.5) == 1.5, "tempo com offset");

        var txt = ConversorPartituraAntiga.ImportarTxt("3|RD;2.5|CR;2|PHH;1.5|FT;1.25|LT;1|HT;0.75|SD;0.5|HHO;0|HHC;0|BD", "teste", "Teste");
        int[] esperadas = { 0, 5, 5, 1, 2, 3, 4, 6, 7, 8 };
        Conferir(txt.notas.Select(n => (int)n.peca).SequenceEqual(esperadas), "aliases, ordenação e enums");
        Conferir(txt.notas[1].exigePedalSegurado && !txt.notas[2].exigePedalSegurado, "estados do chimbal");
        foreach (string invalido in new[] { "0|HHC,0|HHO", "1|SD;1.0|Snare", "-1|Kick", "NaN|Kick", "0|99", "0 Kick" })
            DeveRejeitar(() => ConversorPartituraAntiga.ImportarTxt(invalido, "teste", "Teste"), invalido);

        foreach (string invalido in new[] { "", "null", "[]", "{}", "{\"idUnico\":\" \"}",
            "{\"idUnico\":\"a/b\"}", "{\"idUnico\":\"a\",}", "{\"idUnico\":\"a\"}{}",
            "{\"idUnico\":\"a\",\"idUnico\":\"b\"}", "{\"idUnico\":\"a\",\"bpm\":0}",
            "{\"idUnico\":\"a\",\"offsetSegundos\":1e9999}", "{\"idUnico\":\"a\",\"subdivisaoPadrao\":1.5}",
            "{\"idUnico\":\"a\",\"notas\":[null]}", "{\"idUnico\":\"a\",\"notas\":[{}]}",
            "{\"idUnico\":\"a\",\"notas\":[{\"beat\":0,\"peca\":9}]}" })
            DeveRejeitar(() => BeatmapData.DeJson(invalido), invalido);

        mapa.subdivisaoPadrao = 0;
        DeveRejeitar(mapa.Validar, "subdivisão zero");
        mapa.subdivisaoPadrao = 4;
        mapa.offsetSegundos = double.NaN;
        DeveRejeitar(() => mapa.BeatParaSegundos(0), "offset NaN");
        mapa.offsetSegundos = 0;
        mapa.bpm = float.PositiveInfinity;
        DeveRejeitar(() => mapa.SegundosParaBeat(0), "BPM infinito");
        mapa.bpm = 120;
        mapa.notas.Add(null);
        DeveRejeitar(mapa.OrdenarNotas, "nota nula na memória");
        DeveRejeitar(() => mapa.ParaJson(), "não gravar nota nula");
    }

    [MenuItem("Batera/Testes/Verificar estrutura e conversões")]
    public static void Executar()
    {
        string exemplo = File.ReadAllText(Path.Combine(Application.dataPath, "../Documentacao/partitura_teste.json"));
        TestarLogica(exemplo, File.ReadAllText(Path.Combine(Application.dataPath, "Musicas/TheChain/the_chain.json")));
        var antigo = AssetDatabase.LoadAssetAtPath<MapaMusica>("Assets/Prefabs/The Chain - Fleetwood Mac.asset");
        var convertido = ConversorPartituraAntiga.Converter(antigo, "the_chain_convertida");
        var copia = BeatmapData.DeJson(convertido.ParaJson());
        Conferir(copia.ParaJson(false) == convertido.ParaJson(false), "ida e volta do mapa completo");
        Conferir(copia.notas.Count == antigo.notas.Count && copia.bpm == antigo.bpm &&
            copia.offsetSegundos == antigo.offsetPrimeiroBeatSegundos, "metadados e contagem do mapa antigo");
        Debug.Log("Etapa 1: testes de estrutura, JSON e conversões aprovados.");
    }
}
