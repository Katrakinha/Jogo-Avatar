using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

public class RokuEspiritualController : MonoBehaviour
{
    public static RokuEspiritualController Instance { get; private set; }

    private struct DadosMaterialRoku
    {
        public Material material;
        public Color corOriginal;
        public Color emissaoOriginal;
        public int idPropriedadeCor;
        public bool temCor;
        public bool temEmissao;
        public int idPropriedadeOpacidade;
        public bool temOpacidadeCustom;
    }

    [Header("Fade Espiritual")]
    [SerializeField] private float duracaoFadeEntradaPadrao = 1.2f;
    [SerializeField] private float duracaoFadeSaidaPadrao = 1.0f;
    [SerializeField, Range(0.1f, 1f)] private float opacidadeMaxima = 0.88f;
    [SerializeField] private bool iniciarInvisivel = true;
    [SerializeField] private bool forcarMateriaisTransparentesURP = true;
    [SerializeField] private bool desligarSombras = true;
    [SerializeField] private bool usarTempoNaoEscalado = true;

    [Header("Brilho Espiritual (Opcional)")]
    [SerializeField] private bool aplicarBrilhoEspiritual = true;
    [SerializeField] private Color corBrilhoEspiritual = new Color(0.25f, 0.85f, 1f, 1f);
    [SerializeField] private float intensidadeBrilho = 0.6f;

    [Header("Flutuacao Espiritual (Opcional)")]
    [SerializeField] private bool flutuarSuavemente = true;
    [SerializeField] private Transform alvoVisualFlutuacao;
    [SerializeField] private float amplitudeFlutuacao = 0.14f;
    [SerializeField] private float velocidadeFlutuacao = 2.0f;

    [Header("Efeitos e Animator (Opcional)")]
    [SerializeField] private ParticleSystem particulasPresenca;
    [SerializeField] private ParticleSystem particulasTransicao;
    [SerializeField] private Animator animatorRoku;

    [Header("Teste Rapido no Inspector")]
    [SerializeField] private Transform pontoTesteAparicao;
    [SerializeField] private Transform alvoTesteOlhar;

    private static readonly int IdBaseColor = Shader.PropertyToID("_BaseColor");
    private static readonly int IdColor = Shader.PropertyToID("_Color");
    private static readonly int IdEmissionColor = Shader.PropertyToID("_EmissionColor");
    private static readonly int IdSurface = Shader.PropertyToID("_Surface");
    private static readonly int IdBlend = Shader.PropertyToID("_Blend");
    private static readonly int IdSrcBlend = Shader.PropertyToID("_SrcBlend");
    private static readonly int IdDstBlend = Shader.PropertyToID("_DstBlend");
    private static readonly int IdZWrite = Shader.PropertyToID("_ZWrite");
    private static readonly int IdOpacidade = Shader.PropertyToID("_Opacidade");
    private static readonly int IdAlpha = Shader.PropertyToID("_Alpha");

    private readonly List<Renderer> renderizadores = new List<Renderer>();
    private readonly List<DadosMaterialRoku> materiaisInstanciados = new List<DadosMaterialRoku>();

    private Coroutine rotinaFade;
    private Vector3 posicaoBaseFlutuacao;
    private bool flutuacaoInicializada;
    private float fatorFadeAtual;
    private float tempoFlutuacao;

    public bool EstaVisivel => fatorFadeAtual > 0.01f;
    public float FatorFadeAtual => fatorFadeAtual;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;

        if (animatorRoku == null)
        {
            animatorRoku = GetComponentInChildren<Animator>();
        }

        if (alvoVisualFlutuacao == null && transform.childCount > 0)
        {
            alvoVisualFlutuacao = transform.GetChild(0);
        }

        if (alvoVisualFlutuacao != null)
        {
            posicaoBaseFlutuacao = alvoVisualFlutuacao.localPosition;
            flutuacaoInicializada = true;
        }

        PrepararRenderizadoresEMateriais();
        DefinirOpacidadeImediata(iniciarInvisivel ? 0f : 1f);
    }

    private void Update()
    {
        if (!flutuarSuavemente || !flutuacaoInicializada || alvoVisualFlutuacao == null)
        {
            return;
        }

        if (fatorFadeAtual <= 0.001f)
        {
            return;
        }

        tempoFlutuacao += usarTempoNaoEscalado ? Time.unscaledDeltaTime : Time.deltaTime;
        float deslocamentoY = Mathf.Sin(tempoFlutuacao * velocidadeFlutuacao) * amplitudeFlutuacao;
        alvoVisualFlutuacao.localPosition = posicaoBaseFlutuacao + new Vector3(0f, deslocamentoY, 0f);
    }

    private void OnValidate()
    {
        if (Application.isPlaying && materiaisInstanciados.Count > 0)
        {
            AplicarEstadoVisual(fatorFadeAtual);
        }
    }

    public void TeleportarPara(Transform pontoDestino, Transform olharPara = null)
    {
        if (pontoDestino == null) return;

        transform.position = pontoDestino.position;

        if (olharPara != null)
        {
            Vector3 direcao = olharPara.position - transform.position;
            direcao.y = 0f;
            if (direcao.sqrMagnitude > 0.0001f)
            {
                transform.rotation = Quaternion.LookRotation(direcao.normalized, Vector3.up);
            }
            else
            {
                transform.rotation = pontoDestino.rotation;
            }
        }
        else
        {
            transform.rotation = pontoDestino.rotation;
        }
    }

    public Coroutine AparecerEm(Transform pontoDestino, Transform olharPara = null, float duracao = -1f)
    {
        TeleportarPara(pontoDestino, olharPara);
        return Aparecer(duracao);
    }

    public Coroutine Aparecer(float duracao = -1f)
    {
        float tempoFinal = duracao >= 0f ? duracao : duracaoFadeEntradaPadrao;

        if (particulasTransicao != null)
        {
            particulasTransicao.Play();
        }

        if (particulasPresenca != null && !particulasPresenca.isPlaying)
        {
            particulasPresenca.Play();
        }

        return IniciarFade(1f, tempoFinal);
    }

    public Coroutine Desaparecer(float duracao = -1f)
    {
        float tempoFinal = duracao >= 0f ? duracao : duracaoFadeSaidaPadrao;

        if (particulasTransicao != null)
        {
            particulasTransicao.Play();
        }

        if (particulasPresenca != null)
        {
            particulasPresenca.Stop();
        }

        return IniciarFade(0f, tempoFinal);
    }

    public void DefinirOpacidadeImediata(float fatorNormalizado)
    {
        if (rotinaFade != null)
        {
            StopCoroutine(rotinaFade);
            rotinaFade = null;
        }

        fatorFadeAtual = Mathf.Clamp01(fatorNormalizado);
        AplicarEstadoVisual(fatorFadeAtual);

        if (particulasPresenca != null)
        {
            if (fatorFadeAtual > 0.01f)
            {
                particulasPresenca.Play();
            }
            else
            {
                particulasPresenca.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            }
        }
    }

    public void DispararAnimacao(string nomeTrigger)
    {
        if (animatorRoku == null || string.IsNullOrEmpty(nomeTrigger)) return;
        animatorRoku.SetTrigger(nomeTrigger);
    }

    private Coroutine IniciarFade(float alvo, float duracao)
    {
        if (rotinaFade != null)
        {
            StopCoroutine(rotinaFade);
        }

        if (!gameObject.activeInHierarchy || duracao <= 0f)
        {
            DefinirOpacidadeImediata(alvo);
            return null;
        }

        rotinaFade = StartCoroutine(RotinaFade(alvo, duracao));
        return rotinaFade;
    }

    private IEnumerator RotinaFade(float alvo, float duracao)
    {
        float inicial = fatorFadeAtual;
        float tempo = 0f;

        while (tempo < duracao)
        {
            tempo += usarTempoNaoEscalado ? Time.unscaledDeltaTime : Time.deltaTime;
            float t = Mathf.Clamp01(tempo / duracao);
            float suave = Mathf.SmoothStep(0f, 1f, t);
            fatorFadeAtual = Mathf.Lerp(inicial, alvo, suave);
            AplicarEstadoVisual(fatorFadeAtual);
            yield return null;
        }

        fatorFadeAtual = alvo;
        AplicarEstadoVisual(fatorFadeAtual);
        rotinaFade = null;
    }

    private void PrepararRenderizadoresEMateriais()
    {
        renderizadores.Clear();
        materiaisInstanciados.Clear();

        Renderer[] encontrados = GetComponentsInChildren<Renderer>(true);

        for (int i = 0; i < encontrados.Length; i++)
        {
            Renderer r = encontrados[i];
            if (r == null || r is ParticleSystemRenderer) continue;

            if (desligarSombras)
            {
                r.shadowCastingMode = ShadowCastingMode.Off;
                r.receiveShadows = false;
            }

            renderizadores.Add(r);

            Material[] mats = r.materials;
            for (int m = 0; m < mats.Length; m++)
            {
                Material mat = mats[m];
                if (mat == null) continue;

                if (forcarMateriaisTransparentesURP)
                {
                    ConfigurarTransparenciaURP(mat);
                }

                DadosMaterialRoku dados = new DadosMaterialRoku
                {
                    material = mat,
                    temCor = false,
                    temEmissao = mat.HasProperty(IdEmissionColor),
                    temOpacidadeCustom = false
                };

                if (mat.HasProperty(IdBaseColor))
                {
                    dados.temCor = true;
                    dados.idPropriedadeCor = IdBaseColor;
                    dados.corOriginal = mat.GetColor(IdBaseColor);
                }
                else if (mat.HasProperty(IdColor))
                {
                    dados.temCor = true;
                    dados.idPropriedadeCor = IdColor;
                    dados.corOriginal = mat.GetColor(IdColor);
                }

                if (dados.temEmissao)
                {
                    dados.emissaoOriginal = mat.GetColor(IdEmissionColor);
                }

                if (mat.HasProperty(IdOpacidade))
                {
                    dados.temOpacidadeCustom = true;
                    dados.idPropriedadeOpacidade = IdOpacidade;
                }
                else if (mat.HasProperty(IdAlpha))
                {
                    dados.temOpacidadeCustom = true;
                    dados.idPropriedadeOpacidade = IdAlpha;
                }

                materiaisInstanciados.Add(dados);
            }
        }
    }

    private void ConfigurarTransparenciaURP(Material mat)
    {
        if (!mat.HasProperty(IdSurface)) return;

        mat.SetFloat(IdSurface, 1f);
        if (mat.HasProperty(IdBlend)) mat.SetFloat(IdBlend, 0f);
        if (mat.HasProperty(IdSrcBlend)) mat.SetInt(IdSrcBlend, (int)BlendMode.SrcAlpha);
        if (mat.HasProperty(IdDstBlend)) mat.SetInt(IdDstBlend, (int)BlendMode.OneMinusSrcAlpha);
        if (mat.HasProperty(IdZWrite)) mat.SetInt(IdZWrite, 0);

        mat.DisableKeyword("_ALPHATEST_ON");
        mat.DisableKeyword("_ALPHAPREMULTIPLY_ON");
        mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        mat.renderQueue = (int)RenderQueue.Transparent;
    }

    private void AplicarEstadoVisual(float fator)
    {
        bool mostrarMesh = fator > 0.001f;

        for (int i = 0; i < renderizadores.Count; i++)
        {
            if (renderizadores[i] != null)
            {
                renderizadores[i].enabled = mostrarMesh;
            }
        }

        if (!mostrarMesh) return;

        float alphaAlvo = fator * opacidadeMaxima;

        for (int i = 0; i < materiaisInstanciados.Count; i++)
        {
            DadosMaterialRoku dados = materiaisInstanciados[i];
            if (dados.material == null) continue;

            if (dados.temCor)
            {
                Color cor = dados.corOriginal;
                cor.a = dados.corOriginal.a * alphaAlvo;
                dados.material.SetColor(dados.idPropriedadeCor, cor);
            }

            if (dados.temOpacidadeCustom)
            {
                dados.material.SetFloat(dados.idPropriedadeOpacidade, alphaAlvo);
            }

            if (dados.temEmissao && aplicarBrilhoEspiritual)
            {
                dados.material.EnableKeyword("_EMISSION");
                Color emissaoAlvo = dados.emissaoOriginal + (corBrilhoEspiritual * (intensidadeBrilho * fator));
                dados.material.SetColor(IdEmissionColor, emissaoAlvo);
            }
        }
    }

    [ContextMenu("Testar Aparecer")]
    private void ContextTestarAparecer()
    {
        if (!Application.isPlaying) return;

        if (pontoTesteAparicao != null)
        {
            AparecerEm(pontoTesteAparicao, alvoTesteOlhar);
        }
        else
        {
            Aparecer();
        }
    }

    [ContextMenu("Testar Desaparecer")]
    private void ContextTestarDesaparecer()
    {
        if (!Application.isPlaying) return;
        Desaparecer();
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(0.25f, 0.9f, 1f, 0.85f);
        Gizmos.DrawWireSphere(transform.position + Vector3.up * 0.9f, 0.45f);

        Gizmos.color = Color.yellow;
        Gizmos.DrawRay(transform.position + Vector3.up * 0.9f, transform.forward * 1.8f);

        if (flutuarSuavemente)
        {
            Gizmos.color = new Color(0.4f, 1f, 0.8f, 0.5f);
            Vector3 topo = transform.position + Vector3.up * (1.8f + amplitudeFlutuacao);
            Vector3 baseFlut = transform.position + Vector3.up * (1.8f - amplitudeFlutuacao);
            Gizmos.DrawLine(baseFlut, topo);
        }
    }
}