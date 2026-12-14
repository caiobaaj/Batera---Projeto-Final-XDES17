using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

// JsonUtility preenche campos ausentes com zero: isso poderia transformar uma nota incompleta em Kick.
internal sealed class LeitorJsonBeatmap
{
    private static readonly Regex Numero = new Regex(@"\G-?(?:0|[1-9][0-9]*)(?:\.[0-9]+)?(?:[eE][+-]?[0-9]+)?");
    private readonly string texto;
    private int indice;

    private LeitorJsonBeatmap(string texto) => this.texto = texto ?? "";

    internal static BeatmapData Ler(string json)
    {
        var leitor = new LeitorJsonBeatmap(json);
        var mapa = new BeatmapData();
        leitor.Objeto(campo =>
        {
            switch (campo)
            {
                case "idUnico": mapa.idUnico = leitor.Texto(); break;
                case "titulo": mapa.titulo = leitor.Texto(); break;
                case "artista": mapa.artista = leitor.Texto(); break;
                case "bpm": mapa.bpm = (float)leitor.Real(); break;
                case "offsetSegundos": mapa.offsetSegundos = leitor.Real(); break;
                case "subdivisaoPadrao": mapa.subdivisaoPadrao = leitor.Inteiro(); break;
                case "notas": leitor.Notas(mapa); break;
                default: throw leitor.Erro("Campo desconhecido: " + campo);
            }
        });
        leitor.Espacos();
        if (leitor.indice != leitor.texto.Length)
            throw leitor.Erro("Conteúdo após o objeto");
        return mapa;
    }

    private void Notas(BeatmapData mapa)
    {
        Exigir('[');
        if (Consumir(']')) return;
        do
        {
            var nota = new NotaBeatmap();
            var campos = Objeto(campo =>
            {
                switch (campo)
                {
                    case "beat": nota.beat = Real(); break;
                    case "peca": nota.peca = (TipoPecaBateria)Inteiro(); break;
                    case "exigePedalSegurado": nota.exigePedalSegurado = Booleano(); break;
                    default: throw Erro("Campo de nota desconhecido: " + campo);
                }
            });
            if (!campos.Contains("beat") || !campos.Contains("peca"))
                throw Erro("Nota sem beat ou peça");
            mapa.notas.Add(nota);
        } while (Consumir(','));
        Exigir(']');
    }

    private HashSet<string> Objeto(Action<string> lerCampo)
    {
        var campos = new HashSet<string>();
        Exigir('{');
        if (Consumir('}')) return campos;
        do
        {
            string nome = Texto();
            if (!campos.Add(nome)) throw Erro("Campo repetido: " + nome);
            Exigir(':');
            lerCampo(nome);
        } while (Consumir(','));
        Exigir('}');
        return campos;
    }

    private string Texto()
    {
        Exigir('"');
        var valor = new StringBuilder();
        while (indice < texto.Length)
        {
            char c = texto[indice++];
            if (c == '"') return valor.ToString();
            if (c < ' ') throw Erro("Controle não escapado em texto");
            if (c == '\\')
            {
                if (indice == texto.Length) throw Erro("Escape incompleto");
                c = texto[indice++];
                const string escapes = "\"\\/bfnrt";
                int posicao = escapes.IndexOf(c);
                if (posicao >= 0)
                    c = "\"\\/\b\f\n\r\t"[posicao];
                else if (c == 'u' && indice + 4 <= texto.Length &&
                    ushort.TryParse(texto.Substring(indice, 4), NumberStyles.AllowHexSpecifier,
                        CultureInfo.InvariantCulture, out ushort codigo))
                {
                    c = (char)codigo;
                    indice += 4;
                }
                else throw Erro("Escape JSON inválido");
            }
            valor.Append(c);
        }
        throw Erro("Texto sem aspas finais");
    }

    private bool Booleano()
    {
        Espacos();
        foreach (string literal in new[] { "true", "false" })
        {
            if (string.CompareOrdinal(texto, indice, literal, 0, literal.Length) != 0) continue;
            indice += literal.Length;
            return literal == "true";
        }
        throw Erro("Esperado true ou false");
    }

    private string LerNumero()
    {
        Espacos();
        Match resultado = Numero.Match(texto, indice);
        if (!resultado.Success) throw Erro("Esperado um número JSON");
        indice += resultado.Length;
        return resultado.Value;
    }

    private double Real()
    {
        if (double.TryParse(LerNumero(), NumberStyles.Float, CultureInfo.InvariantCulture, out double valor))
            return valor;
        throw Erro("Número fora do intervalo");
    }

    private int Inteiro()
    {
        if (int.TryParse(LerNumero(), NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out int valor))
            return valor;
        throw Erro("Esperado inteiro de 32 bits");
    }

    private void Espacos()
    {
        while (indice < texto.Length && " \t\r\n".IndexOf(texto[indice]) >= 0) indice++;
    }

    private bool Consumir(char esperado)
    {
        Espacos();
        if (indice == texto.Length || texto[indice] != esperado) return false;
        indice++;
        return true;
    }

    private void Exigir(char esperado)
    {
        if (!Consumir(esperado)) throw Erro($"Esperado '{esperado}'");
    }

    private FormatException Erro(string motivo) => new FormatException($"JSON na posição {indice}: {motivo}.");
}
