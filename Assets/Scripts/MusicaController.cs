using System;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.InputSystem;

[RequireComponent(typeof(AudioSource))]
public class MusicaController : MonoBehaviour
{
    public static MusicaController Instancia { get; private set; }

    [Header("UI do Menu Rápido (Legado / Apresentação)")]
    [SerializeField] private GameObject painelMenuInicial;

    [Header("Configuração de Gameplay (Novo Sistema JSON)")]
    [SerializeField] private float tempoAntecedenciaPadrao = 1.2f;
    [SerializeField] private double atrasoInicialSegundos = 1.5;

    [Header("Beatmap da Música (Fallback / Apresentação)")]
    [SerializeField] private MapaMusica mapaAtual;

    [Header("Referências das 9 Peças na Cena (Hierarchy)")]
    [SerializeField] private PecaBateria pecaKick;
    [SerializeField] private PecaBateria pecaSnare;
    [SerializeField] private PecaBateria pecaHighTom;
    [SerializeField] private PecaBateria pecaLowTom;
    [SerializeField] private PecaBateria pecaFloorTom;
    [SerializeField] private PecaBateria pecaHiHat;
    [SerializeField] private PecaBateria pecaHiHatPedal;
    [SerializeField] private PecaBateria pecaCrash;
    [SerializeField] private PecaBateria pecaRide;

    private AudioSource _audioSource;
    private double _dspTimeInicioMusica;
    private double _segundosPorBatida;
    private int _indiceProximaNota;
    private bool _jogoIniciado = false;
    private bool _pausado = false;
    private double _dspTimeInicioPausa;
    private double _offsetLatenciaSegundos = 0.0;
    private bool _fimDeMusicaDisparado = false;

    private BeatmapData _beatmapSessaoAtual;
    private bool _usandoBeatmapSessao = false;
    private string _tituloMusicaAtual = "";

    public double TempoMusicaAtual
    {
        get
        {
            if (!_jogoIniciado) return -999.0;
            double dspReferencia = _pausado ? _dspTimeInicioPausa : AudioSettings.dspTime;
            return (dspReferencia - _dspTimeInicioMusica) - _offsetLatenciaSegundos;
        }
    }

    public double TempoReferenciaAtual => _jogoIniciado ? TempoMusicaAtual : AudioSettings.dspTime;

    public double DuracaoTotalSegundos => (_audioSource != null && _audioSource.clip != null) ? _audioSource.clip.length : 0.0;

    public double TempoDecorridoSegundos
    {
        get
        {
            if (!_jogoIniciado || DuracaoTotalSegundos <= 0.0) return 0.0;
            return Math.Clamp(TempoMusicaAtual, 0.0, DuracaoTotalSegundos);
        }
    }

    public float ProgressoMusica01
    {
        get
        {
            if (!_jogoIniciado || DuracaoTotalSegundos <= 0.0) return 0f;
            return Mathf.Clamp01((float)(TempoDecorridoSegundos / DuracaoTotalSegundos));
        }
    }

    public string TituloMusicaAtual => _tituloMusicaAtual;

    private void Awake()
    {
        if (Instancia != null && Instancia != this)
        {
            Destroy(gameObject);
            return;
        }
        Instancia = this;
        _audioSource = GetComponent<AudioSource>();

        QualitySettings.vSyncCount = 0;
        Application.targetFrameRate = -1;
    }

    private void OnDestroy()
    {
        if (Instancia == this)
            Instancia = null;
    }

    private void Start()
    {
        _audioSource.volume = PlayerPrefs.GetFloat("Batera_VolMusica", 0.8f);
        _offsetLatenciaSegundos = PlayerPrefs.GetFloat("Batera_LatenciaMs", 0f) / 1000.0;

        if (FindAnyObjectByType<ApresentacaoController>() != null)
            return;

        if (GerenciadorSessao.Instancia != null)
        {
            if (painelMenuInicial != null)
                painelMenuInicial.SetActive(false);

            if (GerenciadorSessao.Instancia.ModoAtual == ModoExecucaoGameplay.ModoLivre)
            {
                IniciarModoLivrePeloMenu();
            }
            else if (GerenciadorSessao.Instancia.MusicaAtual != null)
            {
                IniciarJogoPorSessao(
                    GerenciadorSessao.Instancia.MusicaAtual,
                    GerenciadorSessao.Instancia.ModoAtual,
                    GerenciadorSessao.Instancia.BeatInicialPlaytest
                );
            }
            else
            {
                IniciarModoLivrePeloMenu();
            }
            return;
        }

        if (painelMenuInicial == null)
            IniciarJogoPeloMenu();
        else
            painelMenuInicial.SetActive(true);
    }

    public void DefinirVolumeMusica(float volume)
    {
        if (_audioSource != null)
            _audioSource.volume = Mathf.Clamp01(volume);
    }

    public void DefinirLatenciaMs(float ms)
    {
        _offsetLatenciaSegundos = ms / 1000.0;
    }

    public void DefinirPausa(bool pausar)
    {
        if (!_jogoIniciado || _pausado == pausar) return;

        if (pausar)
        {
            _pausado = true;
            _dspTimeInicioPausa = AudioSettings.dspTime;
            _audioSource.Pause();
        }
        else
        {
            double duracaoPausa = AudioSettings.dspTime - _dspTimeInicioPausa;
            _dspTimeInicioMusica += duracaoPausa;
            _pausado = false;

            if (AudioSettings.dspTime < _dspTimeInicioMusica)
            {
                _audioSource.Stop();
                _audioSource.PlayScheduled(_dspTimeInicioMusica);
            }
            else
            {
                _audioSource.UnPause();
            }
        }
    }

    public void IniciarJogoPorSessao(MusicaCarregada musica, ModoExecucaoGameplay modo, double beatInicial = 0.0)
    {
        if (musica == null || musica.beatmap == null || musica.beatmap.bpm <= 0f)
        {
            Debug.LogError("Música ou BPM inválidos!");
            return;
        }

        AudioClip clipParaTocar = musica.ObterAudioParaModo(modo);
        if (clipParaTocar == null)
        {
            Debug.LogError("Nenhum AudioClip disponível para o modo selecionado!");
            return;
        }

        _audioSource.Stop();
        LimparTodasAsAureolas();
        GameplayHUDController.Instancia?.ResetarPlacar();

        _beatmapSessaoAtual = musica.beatmap;
        _beatmapSessaoAtual.OrdenarNotas();
        _usandoBeatmapSessao = true;
        _tituloMusicaAtual = musica.beatmap.titulo;
        _pausado = false;
        _fimDeMusicaDisparado = false;

        _audioSource.clip = clipParaTocar;

        if (beatInicial > 0.0)
        {
            double tempoAlvoInicial = _beatmapSessaoAtual.BeatParaSegundos(beatInicial);
            double offsetAudio = Math.Max(0.0, tempoAlvoInicial - atrasoInicialSegundos);

            _audioSource.time = (float)offsetAudio;
            double dspInicioAudio = AudioSettings.dspTime + 0.15;
            _dspTimeInicioMusica = dspInicioAudio - offsetAudio;
            _audioSource.PlayScheduled(dspInicioAudio);

            _indiceProximaNota = 0;
            while (_indiceProximaNota < _beatmapSessaoAtual.notas.Count &&
                   _beatmapSessaoAtual.notas[_indiceProximaNota].beat < beatInicial)
            {
                _indiceProximaNota++;
            }
        }
        else
        {
            _audioSource.time = 0f;
            _indiceProximaNota = 0;
            _dspTimeInicioMusica = AudioSettings.dspTime + atrasoInicialSegundos;
            _audioSource.PlayScheduled(_dspTimeInicioMusica);
        }

        _jogoIniciado = true;
    }

    public void IniciarJogoPeloMenu()
    {
        if (_jogoIniciado) return;

        if (painelMenuInicial != null)
            painelMenuInicial.SetActive(false);

        if (mapaAtual == null || mapaAtual.bpm <= 0 || mapaAtual.arquivoAudio == null || mapaAtual.tempoAntecedenciaAureola <= 0)
        {
            Debug.LogError("Mapa legado inválido ou não configurado!");
            return;
        }

        _audioSource.Stop();
        LimparTodasAsAureolas();
        GameplayHUDController.Instancia?.ResetarPlacar();
        mapaAtual.OrdenarNotas();

        _usandoBeatmapSessao = false;
        _tituloMusicaAtual = mapaAtual.name;
        _pausado = false;
        _fimDeMusicaDisparado = false;
        _segundosPorBatida = 60.0 / mapaAtual.bpm;
        _indiceProximaNota = 0;
        _dspTimeInicioMusica = AudioSettings.dspTime + atrasoInicialSegundos;

        _audioSource.clip = mapaAtual.arquivoAudio;
        _audioSource.time = 0f;
        _audioSource.PlayScheduled(_dspTimeInicioMusica);

        _jogoIniciado = true;
    }

    public void IniciarModoLivrePeloMenu()
    {
        if (painelMenuInicial != null)
            painelMenuInicial.SetActive(false);

        _audioSource.Stop();
        LimparTodasAsAureolas();
        _usandoBeatmapSessao = false;
        _jogoIniciado = false;
        _pausado = false;
        _fimDeMusicaDisparado = false;
        _tituloMusicaAtual = "Modo Livre";
    }

    public void LimparTodasAsAureolas()
    {
        if (pecaKick != null) pecaKick.LimparAureolasAtivas();
        if (pecaSnare != null) pecaSnare.LimparAureolasAtivas();
        if (pecaHighTom != null) pecaHighTom.LimparAureolasAtivas();
        if (pecaLowTom != null) pecaLowTom.LimparAureolasAtivas();
        if (pecaFloorTom != null) pecaFloorTom.LimparAureolasAtivas();
        if (pecaHiHat != null) pecaHiHat.LimparAureolasAtivas();
        if (pecaHiHatPedal != null) pecaHiHatPedal.LimparAureolasAtivas();
        if (pecaCrash != null) pecaCrash.LimparAureolasAtivas();
        if (pecaRide != null) pecaRide.LimparAureolasAtivas();
    }

    public void ReiniciarJogo()
    {
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    public void VoltarAoMenu()
    {
        _audioSource.Stop();
        LimparTodasAsAureolas();
        _jogoIniciado = false;
        _pausado = false;

        if (GerenciadorSessao.Instancia != null)
            GerenciadorSessao.Instancia.VoltarAoMenu();
        else
            ReiniciarJogo();
    }

    private void Update()
    {
        if (Keyboard.current != null)
        {
            if (Keyboard.current.backspaceKey.wasPressedThisFrame)
            {
                ReiniciarJogo();
                return;
            }

            if (Keyboard.current.escapeKey.wasPressedThisFrame && GerenciadorSessao.Instancia != null)
            {
                VoltarAoMenu();
                return;
            }
        }

        if (!_jogoIniciado || _pausado) return;

        if (_usandoBeatmapSessao)
        {
            if (_beatmapSessaoAtual != null && _beatmapSessaoAtual.notas != null)
            {
                while (_indiceProximaNota < _beatmapSessaoAtual.notas.Count)
                {
                    NotaBeatmap nota = _beatmapSessaoAtual.notas[_indiceProximaNota];
                    double tempoAlvoDSP = _beatmapSessaoAtual.BeatParaSegundos(nota.beat);

                    if (TempoMusicaAtual >= tempoAlvoDSP - tempoAntecedenciaPadrao)
                    {
                        DispararNotaBeatmap(nota.peca, nota.exigePedalSegurado, tempoAlvoDSP, tempoAntecedenciaPadrao);
                        _indiceProximaNota++;
                    }
                    else
                    {
                        break;
                    }
                }
            }
        }
        else if (mapaAtual != null && mapaAtual.notas != null)
        {
            while (_indiceProximaNota < mapaAtual.notas.Count)
            {
                NotaMapa nota = mapaAtual.notas[_indiceProximaNota];
                double tempoAlvoDSP = mapaAtual.offsetPrimeiroBeatSegundos + (nota.batida * _segundosPorBatida);

                if (TempoMusicaAtual >= tempoAlvoDSP - mapaAtual.tempoAntecedenciaAureola)
                {
                    DispararNotaNaPeca(nota.tipoNota, tempoAlvoDSP, mapaAtual.tempoAntecedenciaAureola);
                    _indiceProximaNota++;
                }
                else
                {
                    break;
                }
            }
        }

        // Detecta o fim natural da música e abre a tela de resultados
        if (!_fimDeMusicaDisparado && DuracaoTotalSegundos > 0.0 && TempoMusicaAtual >= DuracaoTotalSegundos + 0.8)
        {
            _fimDeMusicaDisparado = true;
            _jogoIniciado = false;
            GameplayHUDController.Instancia?.MostrarTelaFimDeMusica(_tituloMusicaAtual);
        }
    }

    private void DispararNotaBeatmap(TipoPecaBateria peca, bool exigePedalSegurado, double tempoAlvo, float antecedencia)
    {
        switch (peca)
        {
            case TipoPecaBateria.Kick: pecaKick?.CriarAureola(tempoAlvo, antecedencia); break;
            case TipoPecaBateria.Snare: pecaSnare?.CriarAureola(tempoAlvo, antecedencia); break;
            case TipoPecaBateria.HighTom: pecaHighTom?.CriarAureola(tempoAlvo, antecedencia); break;
            case TipoPecaBateria.LowTom: pecaLowTom?.CriarAureola(tempoAlvo, antecedencia); break;
            case TipoPecaBateria.FloorTom: pecaFloorTom?.CriarAureola(tempoAlvo, antecedencia); break;
            case TipoPecaBateria.HiHat: pecaHiHat?.CriarAureola(tempoAlvo, antecedencia, exigePedalSegurado); break;
            case TipoPecaBateria.HiHatPedal: pecaHiHatPedal?.CriarAureola(tempoAlvo, antecedencia); break;
            case TipoPecaBateria.Crash: pecaCrash?.CriarAureola(tempoAlvo, antecedencia); break;
            case TipoPecaBateria.Ride: pecaRide?.CriarAureola(tempoAlvo, antecedencia); break;
        }
    }

    private void DispararNotaNaPeca(TipoNotaBateria tipoNota, double tempoAlvo, float antecedencia)
    {
        switch (tipoNota)
        {
            case TipoNotaBateria.Kick: pecaKick?.CriarAureola(tempoAlvo, antecedencia); break;
            case TipoNotaBateria.Snare: pecaSnare?.CriarAureola(tempoAlvo, antecedencia); break;
            case TipoNotaBateria.HighTom: pecaHighTom?.CriarAureola(tempoAlvo, antecedencia); break;
            case TipoNotaBateria.LowTom: pecaLowTom?.CriarAureola(tempoAlvo, antecedencia); break;
            case TipoNotaBateria.FloorTom: pecaFloorTom?.CriarAureola(tempoAlvo, antecedencia); break;
            case TipoNotaBateria.HiHatClosed: pecaHiHat?.CriarAureola(tempoAlvo, antecedencia, exigePedalSegurado: true); break;
            case TipoNotaBateria.HiHatOpen: pecaHiHat?.CriarAureola(tempoAlvo, antecedencia, exigePedalSegurado: false); break;
            case TipoNotaBateria.HiHatPedal: pecaHiHatPedal?.CriarAureola(tempoAlvo, antecedencia); break;
            case TipoNotaBateria.Crash: pecaCrash?.CriarAureola(tempoAlvo, antecedencia); break;
            case TipoNotaBateria.Ride: pecaRide?.CriarAureola(tempoAlvo, antecedencia); break;
        }
    }
}