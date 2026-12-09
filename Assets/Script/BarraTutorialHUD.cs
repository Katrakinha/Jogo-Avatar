using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

[Serializable]
public struct PedidoComandoHUD
{
    public AcaoTutorialHUD acao;
    public string textoOpcional;
}

public class BarraTutorialHUD : MonoBehaviour
{
    public static BarraTutorialHUD Instance { get; private set; }

    [Header("Referencias da Barra")]
    [SerializeField] private CanvasGroup canvasGroup;
    [SerializeField] private RectTransform containerComandos;

    [Header("Icones e Prefab de Comando")]
    [SerializeField] private BancoIconesTutorial bancoIcones;
    [SerializeField] private ComandoTutorialUI prefabComandoBase;

    [Header("Animacao de Entrada e Saida")]
    [SerializeField] private float duracaoFadeEntrada = 0.5f;
    [SerializeField] private float duracaoFadeSaida = 0.4f;
    [SerializeField] private bool iniciarVisivel = false;
    [SerializeField] private bool usarTempoNaoEscalado = true;

    [Header("Teste Rapido no Inspector")]
    [SerializeField] private List<PedidoComandoHUD> comandosDeTeste = new List<PedidoComandoHUD>();
    [SerializeField] private bool mostrarComandosDeTesteAoIniciar = false;

    private Coroutine rotinaFade;
    private bool estaVisivel;

    public RectTransform ContainerComandos => containerComandos;
    public bool EstaVisivel => estaVisivel;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;

        if (canvasGroup == null)
        {
            canvasGroup = GetComponent<CanvasGroup>();
        }

        if (containerComandos == null)
        {
            containerComandos = GetComponent<RectTransform>();
        }

        if (canvasGroup != null)
        {
            canvasGroup.interactable = false;
            canvasGroup.blocksRaycasts = false;
        }

        DefinirVisibilidadeImediata(iniciarVisivel);
    }

    private void Start()
    {
        if (mostrarComandosDeTesteAoIniciar && comandosDeTeste.Count > 0)
        {
            MostrarComandos(comandosDeTeste);
        }
    }

    public void MostrarComandos(params AcaoTutorialHUD[] acoes)
    {
        if (acoes == null || acoes.Length == 0)
        {
            EsconderBarra();
            return;
        }

        List<PedidoComandoHUD> lista = new List<PedidoComandoHUD>(acoes.Length);
        for (int i = 0; i < acoes.Length; i++)
        {
            lista.Add(new PedidoComandoHUD { acao = acoes[i], textoOpcional = string.Empty });
        }

        MostrarComandos(lista);
    }

    public void MostrarComandos(IList<PedidoComandoHUD> pedidos)
    {
        if (bancoIcones == null || prefabComandoBase == null || containerComandos == null)
        {
            return;
        }

        LimparComandos();

        for (int i = 0; i < pedidos.Count; i++)
        {
            MapeamentoComandoHUD mapeamento = bancoIcones.ObterMapeamento(pedidos[i].acao);
            if (mapeamento == null) continue;

            ComandoTutorialUI novoComando = Instantiate(prefabComandoBase, containerComandos, false);
            novoComando.Configurar(mapeamento, pedidos[i].textoOpcional);
        }

        AtualizarLayout();
        MostrarBarra();
    }

    public void MostrarBarra()
    {
        estaVisivel = true;
        IniciarFade(1f, duracaoFadeEntrada);
    }

    public void EsconderBarra()
    {
        estaVisivel = false;
        IniciarFade(0f, duracaoFadeSaida);
    }

    public void DefinirVisibilidadeImediata(bool visivel)
    {
        estaVisivel = visivel;

        if (rotinaFade != null)
        {
            StopCoroutine(rotinaFade);
            rotinaFade = null;
        }

        if (canvasGroup != null)
        {
            canvasGroup.alpha = visivel ? 1f : 0f;
        }
    }

    public void LimparComandos()
    {
        if (containerComandos == null) return;

        for (int i = containerComandos.childCount - 1; i >= 0; i--)
        {
            Destroy(containerComandos.GetChild(i).gameObject);
        }

        AtualizarLayout();
    }

    public void AtualizarLayout()
    {
        if (containerComandos != null)
        {
            Canvas.ForceUpdateCanvases();
            LayoutRebuilder.ForceRebuildLayoutImmediate(containerComandos);
        }
    }

    private void IniciarFade(float alphaAlvo, float duracao)
    {
        if (canvasGroup == null) return;

        if (rotinaFade != null)
        {
            StopCoroutine(rotinaFade);
        }

        if (!gameObject.activeInHierarchy || duracao <= 0f)
        {
            canvasGroup.alpha = alphaAlvo;
            return;
        }

        rotinaFade = StartCoroutine(RotinaFade(alphaAlvo, duracao));
    }

    private IEnumerator RotinaFade(float alphaAlvo, float duracao)
    {
        float alphaInicial = canvasGroup.alpha;
        float tempo = 0f;

        while (tempo < duracao)
        {
            tempo += usarTempoNaoEscalado ? Time.unscaledDeltaTime : Time.deltaTime;
            float t = Mathf.Clamp01(tempo / duracao);
            float suave = Mathf.SmoothStep(0f, 1f, t);
            canvasGroup.alpha = Mathf.Lerp(alphaInicial, alphaAlvo, suave);
            yield return null;
        }

        canvasGroup.alpha = alphaAlvo;
        rotinaFade = null;
    }

    [ContextMenu("Testar Mostrar Comandos")]
    private void ContextMostrarComandosTeste()
    {
        if (comandosDeTeste.Count > 0)
        {
            MostrarComandos(comandosDeTeste);
        }
    }

    [ContextMenu("Testar Mostrar Barra")]
    private void ContextMostrarBarra()
    {
        MostrarBarra();
    }

    [ContextMenu("Testar Esconder Barra")]
    private void ContextEsconderBarra()
    {
        EsconderBarra();
    }
}