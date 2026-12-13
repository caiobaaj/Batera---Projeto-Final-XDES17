using System;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using UnityEngine.Video;
using TMPro;

public class ApresentacaoController : MonoBehaviour
{
    [Serializable]
    public class EtapaApresentacao
    {
        public string nomeEtapa;
        [Tooltip("Painel de UI desta etapa. Deixe vazio se for apenas a bateria.")]
        public GameObject painelUI;
        [Tooltip("Quais peças da bateria devem aparecer nesta etapa")]
        public GameObject[] pecasVisiveis;
        [Tooltip("Se marcado, gera auréolas lentas em loop nas peças visíveis para demonstrar acerto/erro")]
        public bool demonstrarAureolaEmLoop;
        [Tooltip("Se marcado, libera o Menu Principal do jogo (The Chain / Modo Livre)")]
        public bool liberarMenuJogoFinal;
    }

    [Serializable]
    public class ItemReferencia
    {
        public string tituloBotao;
        public VideoClip videoGameplay;
        public Sprite logoDoJogo;
        [TextArea(4, 8)]
        public string textoFichaTecnica;
    }

    [Header("Navegação (Use Setas Esquerda / Direita)")]
    [SerializeField] private EtapaApresentacao[] etapas;
    [SerializeField] private GameObject painelMenuJogoFinal;

    [Header("Demonstração de Auréola (Etapa 3)")]
    [SerializeField] private PecaBateria[] pecasDemoAureola;
    [SerializeField] private float intervaloEntreAureolasDemo = 2.5f;
    [SerializeField] private float tempoAntecedenciaDemo = 1.8f;

    [Header("Etapa 4: Jogos de Referência (4 Vídeos + Logo + Texto)")]
    [SerializeField] private VideoPlayer videoPlayerReferencia;
    [SerializeField] private Image imagemLogoReferencia;
    [SerializeField] private TMP_Text textoApoioReferencia;
    [SerializeField] private ItemReferencia[] itensReferencia;

    [Header("Controles do Player de Vídeo")]
    [SerializeField] private Slider sliderVolumeVideo;
    [Range(0f, 1f)]
    [SerializeField] private float volumeInicialVideo = 0.5f;

    private int _etapaAtual = 0;
    private double _proximoSpawnDemoDSP;
    private int _indicePecaDemo = 0;
    private float _volumeAtualVideo;

    private void Start()
    {
        _volumeAtualVideo = volumeInicialVideo;

        if (sliderVolumeVideo != null)
        {
            sliderVolumeVideo.minValue = 0f;
            sliderVolumeVideo.maxValue = 1f;
            sliderVolumeVideo.value = _volumeAtualVideo;
            sliderVolumeVideo.onValueChanged.AddListener(DefinirVolumeVideo);
        }

        IrParaEtapa(0);
    }

    private void Update()
    {
        if (Keyboard.current != null)
        {
            // Navegação entre slides
            if (Keyboard.current.rightArrowKey.wasPressedThisFrame || Keyboard.current.pageDownKey.wasPressedThisFrame)
            {
                AvancarEtapa();
            }
            else if (Keyboard.current.leftArrowKey.wasPressedThisFrame || Keyboard.current.pageUpKey.wasPressedThisFrame)
            {
                VoltarEtapa();
            }

            // Atalhos de teclado na tela de vídeo
            if (videoPlayerReferencia != null && videoPlayerReferencia.clip != null && videoPlayerReferencia.gameObject.activeInHierarchy)
            {
                if (Keyboard.current.kKey.wasPressedThisFrame || Keyboard.current.spaceKey.wasPressedThisFrame)
                {
                    if (videoPlayerReferencia.isPlaying) PausarVideo();
                    else DarPlayVideo();
                }
                else if (Keyboard.current.jKey.wasPressedThisFrame)
                {
                    Voltar10Segundos();
                }
                else if (Keyboard.current.lKey.wasPressedThisFrame)
                {
                    Avancar10Segundos();
                }
                else if (Keyboard.current.mKey.wasPressedThisFrame)
                {
                    if (_volumeAtualVideo > 0.001f) MutarVolumeVideo();
                    else MaximizarVolumeVideo();
                }
                else if (Keyboard.current.upArrowKey.wasPressedThisFrame)
                {
                    DefinirVolumeVideo(Mathf.Clamp01(_volumeAtualVideo + 0.1f));
                }
                else if (Keyboard.current.downArrowKey.wasPressedThisFrame)
                {
                    DefinirVolumeVideo(Mathf.Clamp01(_volumeAtualVideo - 0.1f));
                }
            }
        }

        if (etapas != null && _etapaAtual < etapas.Length && etapas[_etapaAtual].demonstrarAureolaEmLoop)
        {
            if (AudioSettings.dspTime >= _proximoSpawnDemoDSP && pecasDemoAureola != null && pecasDemoAureola.Length > 0)
            {
                PecaBateria peca = pecasDemoAureola[_indicePecaDemo % pecasDemoAureola.Length];
                if (peca != null)
                {
                    peca.CriarAureola(AudioSettings.dspTime + tempoAntecedenciaDemo, tempoAntecedenciaDemo);
                }

                _indicePecaDemo++;
                _proximoSpawnDemoDSP = AudioSettings.dspTime + intervaloEntreAureolasDemo;
            }
        }
    }

    public void AvancarEtapa()
    {
        if (_etapaAtual < etapas.Length - 1)
            IrParaEtapa(_etapaAtual + 1);
    }

    public void VoltarEtapa()
    {
        if (_etapaAtual > 0)
            IrParaEtapa(_etapaAtual - 1);
    }

    public void IrParaEtapa(int indice)
    {
        _etapaAtual = Mathf.Clamp(indice, 0, etapas.Length - 1);

        if (videoPlayerReferencia != null && videoPlayerReferencia.isPlaying)
        {
            videoPlayerReferencia.Stop();
        }

        for (int i = 0; i < etapas.Length; i++)
        {
            if (etapas[i].painelUI != null)
                etapas[i].painelUI.SetActive(false);

            if (etapas[i].pecasVisiveis != null)
            {
                foreach (var peca in etapas[i].pecasVisiveis)
                {
                    if (peca != null) peca.SetActive(false);
                }
            }
        }

        EtapaApresentacao atual = etapas[_etapaAtual];

        if (atual.painelUI != null)
            atual.painelUI.SetActive(true);

        if (atual.pecasVisiveis != null)
        {
            foreach (var peca in atual.pecasVisiveis)
            {
                if (peca != null) peca.SetActive(true);
            }
        }

        if (painelMenuJogoFinal != null)
            painelMenuJogoFinal.SetActive(atual.liberarMenuJogoFinal);

        if (atual.demonstrarAureolaEmLoop)
            _proximoSpawnDemoDSP = AudioSettings.dspTime + 0.5;
    }

    public void SelecionarReferencia(int indice)
    {
        if (itensReferencia == null || indice < 0 || indice >= itensReferencia.Length)
            return;

        ItemReferencia item = itensReferencia[indice];

        if (videoPlayerReferencia != null && item.videoGameplay != null)
        {
            videoPlayerReferencia.Stop();
            videoPlayerReferencia.clip = item.videoGameplay;
            AplicarVolumeNoPlayer();
            videoPlayerReferencia.Play();
        }

        if (imagemLogoReferencia != null)
        {
            imagemLogoReferencia.sprite = item.logoDoJogo;
            imagemLogoReferencia.preserveAspect = true;
            imagemLogoReferencia.enabled = (item.logoDoJogo != null);
        }

        if (textoApoioReferencia != null)
        {
            textoApoioReferencia.text = item.textoFichaTecnica;
        }
    }

    // ====================================================
    // AS 7 FUNÇÕES SEPARADAS PARA OS BOTÕES DO VÍDEO
    // ====================================================

    // 1. Dar Play
    public void DarPlayVideo()
    {
        if (videoPlayerReferencia == null || videoPlayerReferencia.clip == null) return;
        videoPlayerReferencia.Play();
    }

    // 2. Dar Pause
    public void PausarVideo()
    {
        if (videoPlayerReferencia == null || videoPlayerReferencia.clip == null) return;
        videoPlayerReferencia.Pause();
    }

    // 3. Avançar 10 segundos
    public void Avancar10Segundos()
    {
        if (videoPlayerReferencia == null || videoPlayerReferencia.clip == null) return;
        videoPlayerReferencia.time = Math.Min(videoPlayerReferencia.length, videoPlayerReferencia.time + 10.0);
    }

    // 4. Voltar 10 segundos
    public void Voltar10Segundos()
    {
        if (videoPlayerReferencia == null || videoPlayerReferencia.clip == null) return;
        videoPlayerReferencia.time = Math.Max(0.0, videoPlayerReferencia.time - 10.0);
    }

    // 5. Reiniciar vídeo
    public void ReiniciarVideo()
    {
        if (videoPlayerReferencia == null || videoPlayerReferencia.clip == null) return;
        videoPlayerReferencia.time = 0.0;
        videoPlayerReferencia.Play();
    }

    // 6. Mutar completamente o volume (e zera o Slider visualmente)
    public void MutarVolumeVideo()
    {
        DefinirVolumeVideo(0f);
    }

    // 7. Maximizar o volume (e coloca o Slider no máximo visualmente)
    public void MaximizarVolumeVideo()
    {
        DefinirVolumeVideo(1f);
    }

    // Sincroniza o Slider + Volume real do VideoPlayer
    public void DefinirVolumeVideo(float novoVolume)
    {
        _volumeAtualVideo = Mathf.Clamp01(novoVolume);

        if (sliderVolumeVideo != null)
        {
            sliderVolumeVideo.SetValueWithoutNotify(_volumeAtualVideo);
        }

        AplicarVolumeNoPlayer();
    }

    private void AplicarVolumeNoPlayer()
    {
        if (videoPlayerReferencia == null) return;

        if (videoPlayerReferencia.audioOutputMode == VideoAudioOutputMode.Direct)
        {
            videoPlayerReferencia.SetDirectAudioVolume(0, _volumeAtualVideo);
        }
        else if (videoPlayerReferencia.audioOutputMode == VideoAudioOutputMode.AudioSource && videoPlayerReferencia.GetTargetAudioSource(0) != null)
        {
            videoPlayerReferencia.GetTargetAudioSource(0).volume = _volumeAtualVideo;
        }
    }
}