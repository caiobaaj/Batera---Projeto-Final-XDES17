using System;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class ItemListaMusicaUI : MonoBehaviour
{
    [SerializeField] private Button botaoSelecionar;
    [SerializeField] private TMP_Text textoTitulo;
    [SerializeField] private TMP_Text textoSubtitulo;
    [SerializeField] private Image imagemFundo;
    [SerializeField] private Color corNormal = new Color(0.15f, 0.15f, 0.18f, 1f);
    [SerializeField] private Color corSelecionado = new Color(0.86f, 0.08f, 0.24f, 1f);

    private MusicaCarregada _musica;

    public void Configurar(MusicaCarregada musica, Action<MusicaCarregada> aoClicar)
    {
        _musica = musica;

        if (textoTitulo != null)
            textoTitulo.text = musica.beatmap.titulo;

        if (textoSubtitulo != null)
            textoSubtitulo.text = $"{musica.beatmap.artista} • {musica.beatmap.bpm:0.#} BPM";

        if (botaoSelecionar != null)
        {
            botaoSelecionar.onClick.RemoveAllListeners();
            botaoSelecionar.onClick.AddListener(() => aoClicar?.Invoke(_musica));
        }
    }

    public void DefinirSelecionado(bool selecionado)
    {
        if (imagemFundo != null)
            imagemFundo.color = selecionado ? corSelecionado : corNormal;
    }

    public MusicaCarregada Musica => _musica;
}