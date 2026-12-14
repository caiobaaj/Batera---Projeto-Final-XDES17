using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

public enum ModoExecucaoGameplay
{
    JogoSemBateria,
    JogoComBateria,
    ModoLivre
}

public class MusicaCarregada
{
    public BeatmapData beatmap;
    public AudioClip audioCompleto;
    public AudioClip audioSemBateria;
    public Sprite capa;
    public bool ehMusicaEmbutida;

    public bool TemAudioSemBateria => audioSemBateria != null;

    public AudioClip ObterAudioParaModo(ModoExecucaoGameplay modo)
    {
        if (modo == ModoExecucaoGameplay.JogoSemBateria && audioSemBateria != null)
            return audioSemBateria;

        return audioCompleto != null ? audioCompleto : audioSemBateria;
    }
}

public class GerenciadorSessao : MonoBehaviour
{
    public static GerenciadorSessao Instancia { get; private set; }

    [Header("Nomes das Cenas")]
    [SerializeField] private string nomeCenaMenu = "Scene_MenuPrincipal";
    [SerializeField] private string nomeCenaGameplay = "Scene_Gameplay";
    [SerializeField] private string nomeCenaEditor = "Scene_Editor";

    [Header("Músicas Embutidas no Projeto")]
    [SerializeField] private List<MusicaCatalogoSO> musicasEmbutidas = new List<MusicaCatalogoSO>();

    public List<MusicaCarregada> Biblioteca { get; private set; } = new List<MusicaCarregada>();
    public MusicaCarregada MusicaAtual { get; private set; }
    public ModoExecucaoGameplay ModoAtual { get; private set; } = ModoExecucaoGameplay.JogoSemBateria;

    // Usado na Fase 4 para testar no gameplay a partir de um ponto específico do editor
    public double BeatInicialPlaytest { get; set; } = 0.0;
    public bool RetornarParaEditorAoSair { get; set; } = false;

    private void Awake()
    {
        if (Instancia != null && Instancia != this)
        {
            Destroy(gameObject);
            return;
        }

        Instancia = this;
        DontDestroyOnLoad(gameObject);
        CarregarBibliotecaInicial();
    }

    private void CarregarBibliotecaInicial()
    {
        Biblioteca.Clear();

        foreach (var so in musicasEmbutidas)
        {
            if (so != null)
                Biblioteca.Add(so.CriarInstanciaCarregada());
        }

        if (Biblioteca.Count > 0)
            MusicaAtual = Biblioteca[0];
    }

    public void AdicionarOuAtualizarMusicaCustom(MusicaCarregada novaMusica)
    {
        if (novaMusica == null || novaMusica.beatmap == null) return;

        int existente = Biblioteca.FindIndex(m => m.beatmap.idUnico == novaMusica.beatmap.idUnico);
        if (existente >= 0)
            Biblioteca[existente] = novaMusica;
        else
            Biblioteca.Add(novaMusica);

        MusicaAtual = novaMusica;
    }

    public void SelecionarMusica(MusicaCarregada musica)
    {
        MusicaAtual = musica;
    }

    public void IniciarGameplay(MusicaCarregada musica, ModoExecucaoGameplay modo, double beatInicial = 0.0, bool voltarParaEditor = false)
    {
        MusicaAtual = musica;
        ModoAtual = modo;
        BeatInicialPlaytest = beatInicial;
        RetornarParaEditorAoSair = voltarParaEditor;
        SceneManager.LoadScene(nomeCenaGameplay);
    }

    public void IniciarModoLivre()
    {
        ModoAtual = ModoExecucaoGameplay.ModoLivre;
        BeatInicialPlaytest = 0.0;
        RetornarParaEditorAoSair = false;
        SceneManager.LoadScene(nomeCenaGameplay);
    }

    public void AbrirEditor(MusicaCarregada musicaParaEditar = null)
    {
        MusicaAtual = musicaParaEditar;
        RetornarParaEditorAoSair = false;
        SceneManager.LoadScene(nomeCenaEditor);
    }

    public void VoltarAoMenu()
    {
        if (RetornarParaEditorAoSair)
        {
            RetornarParaEditorAoSair = false;
            SceneManager.LoadScene(nomeCenaEditor);
            return;
        }

        SceneManager.LoadScene(nomeCenaMenu);
    }
}