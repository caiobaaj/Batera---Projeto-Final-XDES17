using System;
using System.Collections;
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
    public string pastaOrigem;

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

    public event Action BibliotecaAtualizada;
    public event Action<bool> EstadoCarregamentoAlterado;
    public bool Carregando { get; private set; }
    private bool inicializado;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void GarantirInstancia()
    {
        if (Instancia == null) new GameObject("GerenciadorSessao").AddComponent<GerenciadorSessao>();
    }

    private void Awake()
    {
        if (Instancia != null && Instancia != this)
        {
            Destroy(gameObject);
            return;
        }

        Instancia = this;
        if (transform.parent != null) transform.SetParent(null);
        DontDestroyOnLoad(gameObject);
        CarregarBibliotecaInicial();
        StartCoroutine(AtualizarBiblioteca());
    }

    private void OnDestroy() { if (Instancia == this) Instancia = null; }

    private void CarregarBibliotecaInicial()
    {
        if (inicializado) return;
        inicializado = true;
        var catalogos = new List<MusicaCatalogoSO>(musicasEmbutidas);
        catalogos.AddRange(Resources.LoadAll<MusicaCatalogoSO>("Catalogo"));
        var registro = Resources.Load<CatalogoRegistro>("CatalogoRegistro");
        if (registro != null && registro.musicas != null) catalogos.AddRange(registro.musicas);
        foreach (var so in catalogos)
        {
            if (so == null) continue;
            try { Inserir(so.CriarInstanciaCarregada(), false); }
            catch (Exception e) { Debug.LogWarning(so.name + ": " + e.Message); }
        }
        if (Biblioteca.Count > 0) MusicaAtual = Biblioteca[0];
    }

    public IEnumerator AtualizarBiblioteca()
    {
        if (Carregando) yield break;
        Carregando = true;
        EstadoCarregamentoAlterado?.Invoke(true);
        try
        {
            yield return CarregadorMusicasExternas.Carregar(m => Inserir(m, false));
            if (MusicaAtual == null && Biblioteca.Count > 0) MusicaAtual = Biblioteca[0];
        }
        finally
        {
            Carregando = false;
            EstadoCarregamentoAlterado?.Invoke(false);
            BibliotecaAtualizada?.Invoke();
        }
    }

    private void Inserir(MusicaCarregada musica, bool selecionar)
    {
        if (musica?.beatmap == null || string.IsNullOrWhiteSpace(musica.beatmap.idUnico)) return;
        int i = Biblioteca.FindIndex(m => string.Equals(m.beatmap.idUnico, musica.beatmap.idUnico, StringComparison.OrdinalIgnoreCase));
        if (i >= 0)
        {
            if (Biblioteca[i].ehMusicaEmbutida) return;
            if (MusicaAtual == Biblioteca[i]) MusicaAtual = musica;
            Biblioteca[i] = musica;
        }
        else Biblioteca.Add(musica);
        if (selecionar) MusicaAtual = musica;
    }

    public void AdicionarOuAtualizarMusicaCustom(MusicaCarregada novaMusica)
    {
        Inserir(novaMusica, true);
        BibliotecaAtualizada?.Invoke();
    }

    [ContextMenu("Diagnosticar biblioteca")]
    public void DiagnosticarBiblioteca()
    {
        foreach (var m in Biblioteca)
            Debug.Log($"{m.beatmap.titulo} | {m.beatmap.bpm} BPM | {m.beatmap.notas.Count} notas | completo: {m.audioCompleto != null} | drumless: {m.audioSemBateria != null} | {(m.ehMusicaEmbutida ? "Interna" : m.pastaOrigem)}");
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