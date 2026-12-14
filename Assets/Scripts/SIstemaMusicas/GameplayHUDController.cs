using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using TMPro;

public enum ResultadoToque
{
    Perfeito,
    Bom,
    Ruim,
    Miss
}

public class GameplayHUDController : MonoBehaviour
{
    public static GameplayHUDController Instancia { get; private set; }

    [Header("HUD Principal (Pontuação e Combo)")]
    [SerializeField] private TMP_Text textoPontuacao;
    [SerializeField] private TMP_Text textoCombo;
    [SerializeField] private TMP_Text textoPrecisao;
    [SerializeField] private TMP_Text textoFeedback;

    [Header("Cores do Texto de Feedback")]
    [SerializeField] private Color corPerfeito = Color.cyan;
    [SerializeField] private Color corBom = Color.green;
    [SerializeField] private Color corRuim = Color.yellow;
    [SerializeField] private Color corMiss = Color.red;
    [SerializeField] private float duracaoFeedback = 0.55f;

    [Header("Barra de Progresso da Música")]
    [SerializeField] private Slider sliderProgresso;
    [SerializeField] private TMP_Text textoPorcentagem;
    [SerializeField] private TMP_Text textoTempoMusica;

    [Header("Painel de Configurações / Calibração (Opcional)")]
    [SerializeField] private GameObject painelConfiguracoes;
    [SerializeField] private Slider sliderVolumeMusica;
    [SerializeField] private TMP_Text textoVolumeMusica;
    [SerializeField] private Slider sliderVolumeBateria;
    [SerializeField] private TMP_Text textoVolumeBateria;
    [SerializeField] private Slider sliderLatenciaMs;
    [SerializeField] private TMP_Text textoLatenciaMs;

    [Header("Tela de Fim de Música")]
    [SerializeField] private GameObject painelFimMusica;
    [SerializeField] private TMP_Text textoFimTitulo;
    [SerializeField] private TMP_Text textoFimRank;
    [SerializeField] private TMP_Text textoFimPontuacao;
    [SerializeField] private TMP_Text textoFimPrecisao;
    [SerializeField] private TMP_Text textoFimComboMax;
    [SerializeField] private TMP_Text textoFimDetalhes;

    private const string PREF_VOL_MUSICA = "Batera_VolMusica";
    private const string PREF_VOL_BATERIA = "Batera_VolBateria";
    private const string PREF_LATENCIA_MS = "Batera_LatenciaMs";

    private int _pontuacao;
    private int _combo;
    private int _comboMaximo;
    private int _perfeitos;
    private int _bons;
    private int _ruins;
    private int _misses;

    private Coroutine _rotinaFeedback;

    private void Awake()
    {
        if (Instancia != null && Instancia != this)
        {
            Destroy(gameObject);
            return;
        }
        Instancia = this;
    }

    private void Start()
    {
        if (painelConfiguracoes != null) painelConfiguracoes.SetActive(false);
        if (painelFimMusica != null) painelFimMusica.SetActive(false);
        if (textoFeedback != null) textoFeedback.text = "";

        CarregarPreferencias();
        ResetarPlacar();
    }

    private void Update()
    {
        // Tecla TAB abre/fecha o painel de Volume e Latência
        if (Keyboard.current != null && Keyboard.current.tabKey.wasPressedThisFrame)
        {
            AlternarPainelConfiguracoes();
        }

        AtualizarBarraProgresso();
    }

    private void CarregarPreferencias()
    {
        float volMusica = PlayerPrefs.GetFloat(PREF_VOL_MUSICA, 0.8f);
        float volBateria = PlayerPrefs.GetFloat(PREF_VOL_BATERIA, 1.0f);
        float latenciaMs = PlayerPrefs.GetFloat(PREF_LATENCIA_MS, 0f);

        if (sliderVolumeMusica != null)
        {
            sliderVolumeMusica.minValue = 0f;
            sliderVolumeMusica.maxValue = 1f;
            sliderVolumeMusica.SetValueWithoutNotify(volMusica);
            sliderVolumeMusica.onValueChanged.AddListener(DefinirVolumeMusica);
        }

        if (sliderVolumeBateria != null)
        {
            sliderVolumeBateria.minValue = 0f;
            sliderVolumeBateria.maxValue = 1f;
            sliderVolumeBateria.SetValueWithoutNotify(volBateria);
            sliderVolumeBateria.onValueChanged.AddListener(DefinirVolumeBateria);
        }

        if (sliderLatenciaMs != null)
        {
            sliderLatenciaMs.minValue = -200f;
            sliderLatenciaMs.maxValue = 200f;
            sliderLatenciaMs.wholeNumbers = true;
            sliderLatenciaMs.SetValueWithoutNotify(latenciaMs);
            sliderLatenciaMs.onValueChanged.AddListener(DefinirLatenciaMs);
        }

        DefinirVolumeMusica(volMusica);
        DefinirVolumeBateria(volBateria);
        DefinirLatenciaMs(latenciaMs);
    }

    public void ResetarPlacar()
    {
        _pontuacao = 0;
        _combo = 0;
        _comboMaximo = 0;
        _perfeitos = 0;
        _bons = 0;
        _ruins = 0;
        _misses = 0;

        if (painelFimMusica != null) painelFimMusica.SetActive(false);
        AtualizarTextosPlacar();
    }

    public void RegistrarResultado(ResultadoToque resultado)
    {
        switch (resultado)
        {
            case ResultadoToque.Perfeito:
                _perfeitos++;
                _combo++;
                _pontuacao += 300 + (_combo * 10);
                MostrarFeedback("PERFEITO!", corPerfeito);
                break;

            case ResultadoToque.Bom:
                _bons++;
                _combo++;
                _pontuacao += 150 + (_combo * 5);
                MostrarFeedback("BOM!", corBom);
                break;

            case ResultadoToque.Ruim:
                _ruins++;
                _combo = 0;
                _pontuacao += 50;
                MostrarFeedback("RUIM", corRuim);
                break;

            case ResultadoToque.Miss:
                _misses++;
                _combo = 0;
                MostrarFeedback("MISS", corMiss);
                break;
        }

        if (_combo > _comboMaximo)
            _comboMaximo = _combo;

        AtualizarTextosPlacar();
    }

    private float CalcularPrecisaoPorcentagem()
    {
        int total = _perfeitos + _bons + _ruins + _misses;
        if (total == 0) return 100f;

        float somaPonderada = (_perfeitos * 1.0f) + (_bons * 0.65f) + (_ruins * 0.25f);
        return (somaPonderada / total) * 100f;
    }

    private void AtualizarTextosPlacar()
    {
        if (textoPontuacao != null)
            textoPontuacao.text = _pontuacao.ToString("N0");

        if (textoCombo != null)
            textoCombo.text = _combo > 1 ? $"{_combo}x" : "";

        if (textoPrecisao != null)
            textoPrecisao.text = $"{CalcularPrecisaoPorcentagem():F1}%";
    }

    private void MostrarFeedback(string mensagem, Color cor)
    {
        if (textoFeedback == null) return;

        if (_rotinaFeedback != null)
            StopCoroutine(_rotinaFeedback);

        _rotinaFeedback = StartCoroutine(AnimarFeedback(mensagem, cor));
    }

    private IEnumerator AnimarFeedback(string mensagem, Color cor)
    {
        textoFeedback.text = mensagem;
        textoFeedback.color = cor;
        textoFeedback.transform.localScale = Vector3.one * 1.25f;

        float tempo = 0f;
        while (tempo < duracaoFeedback)
        {
            tempo += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(tempo / duracaoFeedback);

            textoFeedback.transform.localScale = Vector3.Lerp(Vector3.one * 1.25f, Vector3.one, Mathf.Clamp01(t * 4f));

            Color c = cor;
            c.a = 1f - Mathf.SmoothStep(0f, 1f, t);
            textoFeedback.color = c;

            yield return null;
        }

        textoFeedback.text = "";
        _rotinaFeedback = null;
    }

    private void AtualizarBarraProgresso()
    {
        if (MusicaController.Instancia == null) return;

        float progresso = MusicaController.Instancia.ProgressoMusica01;

        if (sliderProgresso != null)
            sliderProgresso.SetValueWithoutNotify(progresso);

        if (textoPorcentagem != null)
            textoPorcentagem.text = $"{Mathf.RoundToInt(progresso * 100f)}%";

        if (textoTempoMusica != null)
        {
            double atual = MusicaController.Instancia.TempoDecorridoSegundos;
            double total = MusicaController.Instancia.DuracaoTotalSegundos;
            textoTempoMusica.text = $"{FormatarTempo(atual)} / {FormatarTempo(total)}";
        }
    }

    private string FormatarTempo(double segundos)
    {
        int totalSeg = Mathf.Max(0, Mathf.FloorToInt((float)segundos));
        int min = totalSeg / 60;
        int seg = totalSeg % 60;
        return $"{min:00}:{seg:00}";
    }

    public void MostrarTelaFimDeMusica(string tituloMusica)
    {
        if (painelFimMusica == null) return;

        float precisao = CalcularPrecisaoPorcentagem();
        string rank = precisao >= 95f ? "S" :
                      precisao >= 85f ? "A" :
                      precisao >= 70f ? "B" :
                      precisao >= 50f ? "C" : "D";

        if (textoFimTitulo != null) textoFimTitulo.text = tituloMusica;
        if (textoFimRank != null) textoFimRank.text = rank;
        if (textoFimPontuacao != null) textoFimPontuacao.text = $"Pontuação: {_pontuacao:N0}";
        if (textoFimPrecisao != null) textoFimPrecisao.text = $"Precisão: {precisao:F1}%";
        if (textoFimComboMax != null) textoFimComboMax.text = $"Combo Máximo: {_comboMaximo}x";
        if (textoFimDetalhes != null)
            textoFimDetalhes.text = $"Perfeito: {_perfeitos}  |  Bom: {_bons}  |  Ruim: {_ruins}  |  Miss: {_misses}";

        painelFimMusica.SetActive(true);
    }

    // =====================================================
    // MÉTODOS PARA BOTÕES E SLIDERS DA HUD
    // =====================================================

    public void DefinirVolumeMusica(float valor)
    {
        valor = Mathf.Clamp01(valor);
        PlayerPrefs.SetFloat(PREF_VOL_MUSICA, valor);

        if (MusicaController.Instancia != null)
            MusicaController.Instancia.DefinirVolumeMusica(valor);

        if (textoVolumeMusica != null)
            textoVolumeMusica.text = $"Música: {Mathf.RoundToInt(valor * 100f)}%";
    }

    public void DefinirVolumeBateria(float valor)
    {
        valor = Mathf.Clamp01(valor);
        PlayerPrefs.SetFloat(PREF_VOL_BATERIA, valor);
        PecaBateria.VolumeGlobalBateria = valor;

        if (textoVolumeBateria != null)
            textoVolumeBateria.text = $"Bateria: {Mathf.RoundToInt(valor * 100f)}%";
    }

    public void DefinirLatenciaMs(float ms)
    {
        ms = Mathf.Clamp(Mathf.Round(ms), -200f, 200f);
        PlayerPrefs.SetFloat(PREF_LATENCIA_MS, ms);

        if (MusicaController.Instancia != null)
            MusicaController.Instancia.DefinirLatenciaMs(ms);

        if (sliderLatenciaMs != null && Mathf.Abs(sliderLatenciaMs.value - ms) > 0.5f)
            sliderLatenciaMs.SetValueWithoutNotify(ms);

        if (textoLatenciaMs != null)
        {
            string sinal = ms > 0 ? "+" : "";
            textoLatenciaMs.text = $"Latência: {sinal}{ms:0} ms";
        }
    }

    public void AjustarLatenciaDelta(float deltaMs)
    {
        float atual = PlayerPrefs.GetFloat(PREF_LATENCIA_MS, 0f);
        DefinirLatenciaMs(atual + deltaMs);
    }

    public void AlternarPainelConfiguracoes()
    {
        if (painelConfiguracoes == null) return;

        bool abrir = !painelConfiguracoes.activeSelf;
        painelConfiguracoes.SetActive(abrir);

        if (MusicaController.Instancia != null)
            MusicaController.Instancia.DefinirPausa(abrir);

        if (!abrir)
            PlayerPrefs.Save();
    }

    public void BotaoReiniciar()
    {
        PlayerPrefs.Save();
        if (MusicaController.Instancia != null)
            MusicaController.Instancia.ReiniciarJogo();
    }

    public void BotaoVoltarAoMenu()
    {
        PlayerPrefs.Save();
        if (MusicaController.Instancia != null)
            MusicaController.Instancia.VoltarAoMenu();
    }
}