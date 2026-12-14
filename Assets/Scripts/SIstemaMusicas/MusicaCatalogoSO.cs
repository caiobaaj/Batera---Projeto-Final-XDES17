using UnityEngine;

[CreateAssetMenu(fileName = "NovaMusica", menuName = "Batera/Musica do Catalogo")]
public class MusicaCatalogoSO : ScriptableObject
{
    [Header("Arquivo do Mapa (JSON)")]
    [Tooltip("Opcional: se vazio, usa os metadados abaixo com uma lista de notas vazia")]
    public TextAsset arquivoChartJson;

    [Header("Áudios")]
    [Tooltip("Versão original da música (com bateria) — usada no Editor e no modo Tocar Junto")]
    public AudioClip audioCompleto;
    [Tooltip("Versão sem bateria (drumless) — opcional, usada no modo Gameplay principal")]
    public AudioClip audioSemBateria;

    [Header("Visual")]
    public Sprite capa;

    [Header("Fallback (caso ainda não exista arquivoChartJson)")]
    public string tituloFallback = "Sem Título";
    public string artistaFallback = "Artista";
    public float bpmFallback = 120f;

    public MusicaCarregada CriarInstanciaCarregada()
    {
        BeatmapData beatmap;

        if (arquivoChartJson != null && !string.IsNullOrWhiteSpace(arquivoChartJson.text))
        {
            beatmap = BeatmapData.DeJson(arquivoChartJson.text, name);
        }
        else
        {
            beatmap = new BeatmapData
            {
                idUnico = name,
                titulo = tituloFallback,
                artista = artistaFallback,
                bpm = bpmFallback
            };
        }

        if (string.IsNullOrWhiteSpace(beatmap.idUnico))
            beatmap.idUnico = name;

        return new MusicaCarregada
        {
            beatmap = beatmap,
            audioCompleto = audioCompleto,
            audioSemBateria = audioSemBateria,
            capa = capa,
            ehMusicaEmbutida = true
        };
    }
}
