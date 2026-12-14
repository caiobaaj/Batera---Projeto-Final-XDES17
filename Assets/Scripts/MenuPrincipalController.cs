using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class MenuPrincipalController : MonoBehaviour
{
    [Header("Lista de Músicas")]
    [SerializeField] private Transform containerListaMusicas;
    [SerializeField] private ItemListaMusicaUI prefabItemMusica;

    [Header("Painel de Detalhes da Música Selecionada")]
    [SerializeField] private Image imagemCapa;
    [SerializeField] private TMP_Text textoTituloSelecionado;
    [SerializeField] private TMP_Text textoArtistaEBpm;
    [SerializeField] private TMP_Text textoInfoNotas;
    [SerializeField] private Button botaoJogarSemBateria;
    [SerializeField] private Button botaoJogarComBateria;
    [SerializeField] private Button botaoEditarMusica;

    private readonly List<ItemListaMusicaUI> _itensInstanciados = new List<ItemListaMusicaUI>();
    private MusicaCarregada _musicaSelecionada;

    private void Start()
    {
        if (GerenciadorSessao.Instancia != null)
            GerenciadorSessao.Instancia.BibliotecaAtualizada += ConstruirLista;
        ConstruirLista();
    }

    private void OnDestroy()
    {
        if (GerenciadorSessao.Instancia != null)
            GerenciadorSessao.Instancia.BibliotecaAtualizada -= ConstruirLista;
    }

    private void ConstruirLista()
    {
        if (GerenciadorSessao.Instancia == null)
        {
            Debug.LogError("GerenciadorSessao não encontrado na cena!");
            return;
        }

        foreach (Transform filho in containerListaMusicas)
            Destroy(filho.gameObject);

        _itensInstanciados.Clear();

        foreach (var musica in GerenciadorSessao.Instancia.Biblioteca)
        {
            ItemListaMusicaUI item = Instantiate(prefabItemMusica, containerListaMusicas);
            item.Configurar(musica, SelecionarMusica);
            _itensInstanciados.Add(item);
        }

        if (GerenciadorSessao.Instancia.MusicaAtual != null)
            SelecionarMusica(GerenciadorSessao.Instancia.MusicaAtual);
        else if (_itensInstanciados.Count > 0)
            SelecionarMusica(_itensInstanciados[0].Musica);
        else
            AtualizarPainelDetalhes(null);
    }

    private void SelecionarMusica(MusicaCarregada musica)
    {
        _musicaSelecionada = musica;
        GerenciadorSessao.Instancia.SelecionarMusica(musica);

        foreach (var item in _itensInstanciados)
            item.DefinirSelecionado(item.Musica == musica);

        AtualizarPainelDetalhes(musica);
    }

    private void AtualizarPainelDetalhes(MusicaCarregada musica)
    {
        bool temMusica = musica != null;
        bool jogavel = temMusica && musica.beatmap != null && musica.beatmap.notas.Count > 0;

        if (botaoJogarSemBateria != null)
            botaoJogarSemBateria.interactable = jogavel && musica.TemAudioSemBateria;

        if (botaoJogarComBateria != null)
            botaoJogarComBateria.interactable = jogavel && musica.audioCompleto != null;

        if (botaoEditarMusica != null)
            botaoEditarMusica.interactable = temMusica;

        if (!temMusica)
        {
            if (textoTituloSelecionado != null) textoTituloSelecionado.text = "Nenhuma música na biblioteca";
            if (textoArtistaEBpm != null) textoArtistaEBpm.text = "";
            if (textoInfoNotas != null) textoInfoNotas.text = "";
            if (imagemCapa != null) imagemCapa.enabled = false;
            return;
        }

        if (textoTituloSelecionado != null)
            textoTituloSelecionado.text = musica.beatmap.titulo;

        if (textoArtistaEBpm != null)
            textoArtistaEBpm.text = $"{musica.beatmap.artista}  |  {musica.beatmap.bpm:0.#} BPM";

        if (textoInfoNotas != null)
        {
            string avisoFaixa = musica.TemAudioSemBateria ? "Faixa sem bateria disponível" : "Apenas faixa completa";
            textoInfoNotas.text = $"{musica.beatmap.notas.Count} notas mapeadas • {avisoFaixa}";
        }

        if (imagemCapa != null)
        {
            imagemCapa.sprite = musica.capa;
            imagemCapa.preserveAspect = true;
            imagemCapa.enabled = musica.capa != null;
        }
    }

    // =========================================
    // VINCULE ESTES MÉTODOS NOS BOTÕES DO MENU
    // =========================================

    public void BotaoJogarSemBateria()
    {
        if (_musicaSelecionada != null)
            GerenciadorSessao.Instancia.IniciarGameplay(_musicaSelecionada, ModoExecucaoGameplay.JogoSemBateria);
    }

    public void BotaoJogarComBateria()
    {
        if (_musicaSelecionada != null)
            GerenciadorSessao.Instancia.IniciarGameplay(_musicaSelecionada, ModoExecucaoGameplay.JogoComBateria);
    }

    public void BotaoModoLivre()
    {
        GerenciadorSessao.Instancia.IniciarModoLivre();
    }

    public void BotaoEditarMusicaSelecionada()
    {
        GerenciadorSessao.Instancia.AbrirEditor(_musicaSelecionada);
    }

    public void BotaoCriarNovaMusica()
    {
        GerenciadorSessao.Instancia.AbrirEditor(null);
    }
}