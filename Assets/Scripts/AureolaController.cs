using UnityEngine;

public class AureolaController : MonoBehaviour
{
    [Header("Trajetória em Cone")]
    [Tooltip("Altura em unidades do mundo acima da peça onde o aro nasce")]
    [SerializeField] private float alturaInicialCone = 1.6f;
    [Tooltip("Escala inicial do aro no topo do cone")]
    [SerializeField] private float escalaInicial = 2.1f;
    [Tooltip("Escala final do aro quando encosta na peça (1.0 = tamanho exato da peça)")]
    [SerializeField] private float escalaAlvo = 1.0f;

    [Header("Visual do Aro Fino")]
    [Tooltip("Se marcado, desenha um aro fino procedural ajustado ao tamanho da peça (esconde o sprite grosso)")]
    [SerializeField] private bool usarAroFinoProcedural = true;
    [SerializeField] private float espessuraAro = 0.06f;
    [SerializeField] private int segmentosCirculo = 48;
    [SerializeField] private float fatorRaioAro = 0.98f;
    [Range(0.1f, 1f)]
    [SerializeField] private float opacidadeMaxima = 0.9f;

    [Header("Cores e Tempo de Miss")]
    [SerializeField] private Color corNormal = Color.white;
    [SerializeField] private Color corHiHatAberto = new Color(1f, 0.55f, 0.05f, 1f);
    [SerializeField] private float margemMissSegundos = 0.16f;

    public double TempoAlvo { get; private set; }
    public bool ExigePedalSegurado { get; private set; }

    private PecaBateria _pecaDona;
    private SpriteRenderer _spriteRendererProprio;
    private LineRenderer _lineRenderer;
    private double _tempoAntecedencia;
    private bool _ativa;
    private Color _corAtual;
    private Vector3 _centroLocalSprite = Vector3.zero;

    public void ConfigurarPool(PecaBateria pecaDona, SpriteRenderer spriteAlvo, Sprite spriteEspecifico)
    {
        _pecaDona = pecaDona;
        _spriteRendererProprio = GetComponent<SpriteRenderer>();

        if (_spriteRendererProprio != null)
        {
            if (spriteEspecifico != null)
                _spriteRendererProprio.sprite = spriteEspecifico;

            if (spriteAlvo != null)
            {
                _spriteRendererProprio.sortingLayerID = spriteAlvo.sortingLayerID;
                _spriteRendererProprio.sortingOrder = spriteAlvo.sortingOrder + 5;
            }
        }

        if (usarAroFinoProcedural)
        {
            ConfigurarAroProcedural(spriteAlvo);
            if (_spriteRendererProprio != null)
                _spriteRendererProprio.enabled = false;
        }

        gameObject.SetActive(false);
        _ativa = false;
    }

    private void ConfigurarAroProcedural(SpriteRenderer spriteAlvo)
    {
        _lineRenderer = GetComponent<LineRenderer>();
        if (_lineRenderer == null)
            _lineRenderer = gameObject.AddComponent<LineRenderer>();

        _lineRenderer.useWorldSpace = false;
        _lineRenderer.loop = true;
        _lineRenderer.positionCount = segmentosCirculo;
        _lineRenderer.startWidth = espessuraAro;
        _lineRenderer.endWidth = espessuraAro;
        _lineRenderer.numCornerVertices = 2;

        if (spriteAlvo != null)
        {
            _lineRenderer.sortingLayerID = spriteAlvo.sortingLayerID;
            _lineRenderer.sortingOrder = spriteAlvo.sortingOrder + 6;

            if (spriteAlvo.sharedMaterial != null)
                _lineRenderer.sharedMaterial = spriteAlvo.sharedMaterial;
        }

        if (_lineRenderer.sharedMaterial == null)
        {
            Shader shaderPadrao = Shader.Find("Sprites/Default");
            if (shaderPadrao != null)
                _lineRenderer.material = new Material(shaderPadrao);
        }

        float raioX = 0.5f;
        float raioY = 0.5f;
        _centroLocalSprite = Vector3.zero;

        if (spriteAlvo != null && spriteAlvo.sprite != null)
        {
            Bounds b = spriteAlvo.sprite.bounds;
            raioX = b.extents.x * fatorRaioAro;
            raioY = b.extents.y * fatorRaioAro;
            _centroLocalSprite = b.center;
        }

        for (int i = 0; i < segmentosCirculo; i++)
        {
            float angulo = (i / (float)segmentosCirculo) * Mathf.PI * 2f;
            float x = Mathf.Cos(angulo) * raioX;
            float y = Mathf.Sin(angulo) * raioY;
            _lineRenderer.SetPosition(i, new Vector3(x, y, 0f));
        }
    }

    public void AtivarNota(double tempoAlvoDSP, float tempoAntecedencia, bool exigePedalSegurado = false, bool destacarHiHatAberto = false)
    {
        TempoAlvo = tempoAlvoDSP;
        _tempoAntecedencia = Mathf.Max(0.05f, tempoAntecedencia);
        ExigePedalSegurado = exigePedalSegurado;

        _corAtual = destacarHiHatAberto ? corHiHatAberto : corNormal;
        _ativa = true;

        gameObject.SetActive(true);
        AtualizarTransformVisual(0f);
    }

    public void DesativarNota()
    {
        _ativa = false;
        gameObject.SetActive(false);
    }

    private void Update()
    {
        if (!_ativa) return;

        double tempoAtual = MusicaController.Instancia != null
            ? MusicaController.Instancia.TempoReferenciaAtual
            : AudioSettings.dspTime;

        double tempoRestante = TempoAlvo - tempoAtual;

        if (tempoRestante < -margemMissSegundos)
        {
            if (_pecaDona != null)
                _pecaDona.NotificarMissPorTempo(this);
            else
                DesativarNota();
            return;
        }

        float progresso = (float)(1.0 - (tempoRestante / _tempoAntecedencia));
        AtualizarTransformVisual(progresso);
    }

    private void AtualizarTransformVisual(float progressoBruto)
    {
        float t = Mathf.Clamp01(progressoBruto);

        // Diminui o tamanho até encaixar na peça
        float escala = Mathf.Lerp(escalaInicial, escalaAlvo, t);
        transform.localScale = Vector3.one * escala;

        // Desce do topo do cone até a peça (mantendo o sentido vertical na tela mesmo com escalas diferentes)
        float alturaAtual = Mathf.Lerp(alturaInicialCone, 0f, t);
        Vector3 deslocamentoLocal = transform.parent != null
            ? transform.parent.InverseTransformVector(Vector3.up * alturaAtual)
            : Vector3.up * alturaAtual;

        transform.localPosition = _centroLocalSprite + deslocamentoLocal;

        // Fade-in suave no topo para não "piscar" bruscamente
        float alpha = Mathf.Clamp01(t / 0.15f) * opacidadeMaxima;
        Color corComAlpha = _corAtual;
        corComAlpha.a = alpha;

        if (usarAroFinoProcedural && _lineRenderer != null)
        {
            _lineRenderer.startColor = corComAlpha;
            _lineRenderer.endColor = corComAlpha;
        }
        else if (_spriteRendererProprio != null)
        {
            _spriteRendererProprio.color = corComAlpha;
        }
    }
}