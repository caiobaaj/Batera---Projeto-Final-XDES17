using System;
using System.Globalization;

public static class ConversorPartituraAntiga
{
    public static BeatmapData Converter(MapaMusica origem, string idUnico, string artista = "Desconhecido")
    {
        if (origem == null) throw new ArgumentNullException(nameof(origem));
        if (origem.notas == null) throw new FormatException("Mapa antigo sem lista de notas.");
        var mapa = new BeatmapData
        {
            idUnico = idUnico, titulo = origem.nomeMusica, artista = artista,
            bpm = origem.bpm, offsetSegundos = origem.offsetPrimeiroBeatSegundos
        };
        foreach (NotaMapa nota in origem.notas)
            mapa.notas.Add(ConverterNota(nota.batida, nota.tipoNota));
        mapa.Preparar();
        return mapa;
    }

    public static BeatmapData ImportarTxt(string texto, string idUnico, string titulo,
        float bpm = 120f, double offsetSegundos = 0, string artista = "Desconhecido")
    {
        if (texto == null) throw new ArgumentNullException(nameof(texto));
        var mapa = new BeatmapData { idUnico = idUnico, titulo = titulo, artista = artista,
            bpm = bpm, offsetSegundos = offsetSegundos };
        foreach (string entrada in texto.Split(',', ';', '\r', '\n'))
        {
            string limpa = entrada.Trim();
            if (limpa.Length == 0 || limpa.StartsWith("#") || limpa.StartsWith("//")) continue;
            string[] partes = limpa.Split('|');
            if (partes.Length != 2 || !double.TryParse(partes[0], NumberStyles.Float,
                CultureInfo.InvariantCulture, out double beat) ||
                !MapaMusica.TentarConverterPeca(partes[1].Trim(), out TipoNotaBateria tipo))
                throw new FormatException($"Entrada TXT inválida: '{limpa}'. Esperado beat|peça.");
            mapa.notas.Add(ConverterNota(beat, tipo));
        }
        mapa.Preparar();
        return mapa;
    }

    private static NotaBeatmap ConverterNota(double beat, TipoNotaBateria tipo)
    {
        TipoPecaBateria peca;
        switch (tipo)
        {
            case TipoNotaBateria.Kick: peca = TipoPecaBateria.Kick; break;
            case TipoNotaBateria.Snare: peca = TipoPecaBateria.Snare; break;
            case TipoNotaBateria.HighTom: peca = TipoPecaBateria.HighTom; break;
            case TipoNotaBateria.LowTom: peca = TipoPecaBateria.LowTom; break;
            case TipoNotaBateria.FloorTom: peca = TipoPecaBateria.FloorTom; break;
            case TipoNotaBateria.HiHatClosed:
            case TipoNotaBateria.HiHatOpen: peca = TipoPecaBateria.HiHat; break;
            case TipoNotaBateria.HiHatPedal: peca = TipoPecaBateria.HiHatPedal; break;
            case TipoNotaBateria.Crash: peca = TipoPecaBateria.Crash; break;
            case TipoNotaBateria.Ride: peca = TipoPecaBateria.Ride; break;
            default: throw new FormatException($"Tipo de nota antigo desconhecido: {tipo}.");
        }
        return new NotaBeatmap { beat = beat, peca = peca, exigePedalSegurado = tipo == TipoNotaBateria.HiHatClosed };
    }
}
