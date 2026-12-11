using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

[RequireComponent(typeof(Button))]
public class BotaoMenuJuice : MonoBehaviour,
    ISelectHandler,
    IDeselectHandler,
    IPointerEnterHandler,
    IPointerExitHandler,
    IPointerDownHandler,
    IPointerUpHandler,
    ISubmitHandler
{
    [Header("Referencias Visuais do Botao")]
    [SerializeField] private RectTransform conteudoVisual;
    [SerializeField] private Image imagemFundo;
    [SerializeField] private TMP_Text textoBotao;

    [Header("Icones dos 4 Elementos (Laterais)")]
    [SerializeField] private List<Sprite> spritesElementos = new List<Sprite>();
    [SerializeField] private Image iconeEsquerdaOpcional;
    [SerializeField] private Image iconeDireitaOpcional;
    [SerializeField] private Color corIconesElementos = Color.white;
    [SerializeField, Min(10f)] private float tamanhoIcones = 44f;
    [SerializeField] private float distanciaDaBorda = 18f;
    [SerializeField] private float alturaOffsetIcones = 0f;
    [SerializeField] private float amplitudeFlutuacaoIcones = 3.5f;
    [SerializeField] private float velocidadeFlutuacaoIcones = 3.2f;

    [Header("Animacao de Selecao (Juice)")]
    [SerializeField] private float escalaNormal = 1f;
    [SerializeField] private float escalaSelecionado = 1.08f;
    [SerializeField] private bool animarDeslocamentoX = true;
    [SerializeField] private float deslocamentoXSelecionado = 18f;
    [SerializeField] private float velocidadeTransicao = 14f;

    [Header("Animacao de Clique (Punch)")]
    [SerializeField] private float escalaAoClicar = 0.94f;
    [SerializeField] private float duracaoPunchSubmit = 0.12f;

    [Header("Cores do Fundo (Fundo Fixo por Padrao)")]
    [SerializeField] private bool animarCorFundo = false;
    [SerializeField] private Color corFundoNormal = Color.white;
    [SerializeField] private Color corFundoSelecionado = Color.white;

    [Header("Cores do Texto")]
    [SerializeField] private bool animarCorTexto = true;
    [SerializeField] private Color corTextoNormal = new Color(0.14f, 0.14f, 0.16f, 0.85f);
    [SerializeField] private Color corTextoSelecionado = new Color(0.08f, 0.06f, 0.04f, 1f);

    [Header("Sons (Opcional para Depois)")]
    [SerializeField] private AudioSource audioSourceOpcional;
    [SerializeField] private AudioClip somHover;
    [SerializeField] private AudioClip somClique;

    private static readonly List<int> baralhoIndices = new List<int>();
    private static int ultimoParGlobalA = -1;
    private static int ultimoParGlobalB = -1;

    private Button botao;
    private RectTransform alvoTransform;
    private Image iconeEsquerda;
    private Image iconeDireita;
    private bool iconesGeradosAutomaticamente;
    private Vector3 escalaOriginal = Vector3.one;
    private Vector2 posicaoInicialVisual;
    private bool podeAnimarPosicao;
    private bool estaSelecionado;
    private bool estaPressionado;
    private float fatorPunch = 1f;
    private float progressoIcones;
    private int meuUltimoParA = -1;
    private int meuUltimoParB = -1;
    private Coroutine rotinaPunch;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetarBaralhoEstatico()
    {
        baralhoIndices.Clear();
        ultimoParGlobalA = -1;
        ultimoParGlobalB = -1;
    }

    private void Awake()
    {
        botao = GetComponent<Button>();
        alvoTransform = conteudoVisual != null ? conteudoVisual : (RectTransform)transform;

        escalaOriginal = alvoTransform.localScale;
        if (escalaOriginal.sqrMagnitude < 0.0001f)
        {
            escalaOriginal = Vector3.one;
        }

        bool controladoPorLayout = conteudoVisual == (RectTransform)transform &&
                                   transform.parent != null &&
                                   transform.parent.GetComponent<LayoutGroup>() != null;

        podeAnimarPosicao = animarDeslocamentoX && conteudoVisual != null && !controladoPorLayout;

        if (podeAnimarPosicao)
        {
            posicaoInicialVisual = conteudoVisual.anchoredPosition;
        }

        PrepararIconesElementos();
        AplicarEstadoImediato(false);
    }

    private void OnEnable()
    {
        if (alvoTransform == null) return;

        bool selecionadoAgora = EventSystem.current != null &&
                                EventSystem.current.currentSelectedGameObject == gameObject;

        if (selecionadoAgora)
        {
            SortearElementosParaBotao();
        }

        AplicarEstadoImediato(selecionadoAgora);
    }

    private void Update()
    {
        if (alvoTransform == null) return;

        float t = 1f - Mathf.Exp(-velocidadeTransicao * Time.unscaledDeltaTime);

        float escalaBaseAlvo = estaSelecionado ? escalaSelecionado : escalaNormal;
        if (estaPressionado)
        {
            escalaBaseAlvo = escalaAoClicar;
        }

        float escalaFinal = escalaBaseAlvo * fatorPunch;
        alvoTransform.localScale = Vector3.Lerp(alvoTransform.localScale, escalaOriginal * escalaFinal, t);

        if (podeAnimarPosicao)
        {
            Vector2 posAlvo = posicaoInicialVisual + new Vector2(estaSelecionado ? deslocamentoXSelecionado : 0f, 0f);
            conteudoVisual.anchoredPosition = Vector2.Lerp(conteudoVisual.anchoredPosition, posAlvo, t);
        }

        if (animarCorFundo && imagemFundo != null)
        {
            Color corAlvoFundo = estaSelecionado ? corFundoSelecionado : corFundoNormal;
            imagemFundo.color = Color.Lerp(imagemFundo.color, corAlvoFundo, t);
        }

        if (animarCorTexto && textoBotao != null)
        {
            Color corAlvoTexto = estaSelecionado ? corTextoSelecionado : corTextoNormal;
            textoBotao.color = Color.Lerp(textoBotao.color, corAlvoTexto, t);
        }

        AtualizarAnimacaoIcones(t);
    }

    public void OnSelect(BaseEventData eventData)
    {
        if (botao != null && !botao.interactable) return;

        if (!estaSelecionado)
        {
            estaSelecionado = true;
            SortearElementosParaBotao();
            TocarSom(somHover);
        }
    }

    public void OnDeselect(BaseEventData eventData)
    {
        estaSelecionado = false;
        estaPressionado = false;
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (botao != null && !botao.interactable) return;

        if (EventSystem.current != null && EventSystem.current.currentSelectedGameObject != gameObject)
        {
            EventSystem.current.SetSelectedGameObject(gameObject);
        }
        else if (!estaSelecionado)
        {
            estaSelecionado = true;
            SortearElementosParaBotao();
            TocarSom(somHover);
        }
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        estaPressionado = false;
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        if (botao != null && !botao.interactable) return;

        estaPressionado = true;
        TocarSom(somClique);
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        estaPressionado = false;
    }

    public void OnSubmit(BaseEventData eventData)
    {
        if (botao != null && !botao.interactable) return;

        TocarSom(somClique);
        DispararPunch();
    }

    public void DispararPunch()
    {
        if (!gameObject.activeInHierarchy) return;

        if (rotinaPunch != null)
        {
            StopCoroutine(rotinaPunch);
        }

        rotinaPunch = StartCoroutine(RotinaPunch());
    }

    private void PrepararIconesElementos()
    {
        List<Sprite> validos = ObterSpritesValidos();
        if (validos.Count == 0 && iconeEsquerdaOpcional == null && iconeDireitaOpcional == null)
        {
            return;
        }

        if (iconeEsquerdaOpcional != null || iconeDireitaOpcional != null)
        {
            iconeEsquerda = iconeEsquerdaOpcional;
            iconeDireita = iconeDireitaOpcional;
            iconesGeradosAutomaticamente = false;
        }
        else
        {
            iconeEsquerda = CriarIconeLateral("Icone_Elemento_Esq", true);
            iconeDireita = CriarIconeLateral("Icone_Elemento_Dir", false);
            iconesGeradosAutomaticamente = true;
        }
    }

    private Image CriarIconeLateral(string nome, bool esquerda)
    {
        GameObject obj = new GameObject(nome, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        obj.transform.SetParent(alvoTransform, false);

        RectTransform rt = obj.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(esquerda ? 0f : 1f, 0.5f);
        rt.anchorMax = new Vector2(esquerda ? 0f : 1f, 0.5f);
        rt.pivot = new Vector2(esquerda ? 1f : 0f, 0.5f);
        rt.sizeDelta = new Vector2(tamanhoIcones, tamanhoIcones);
        rt.anchoredPosition = new Vector2(esquerda ? -distanciaDaBorda : distanciaDaBorda, alturaOffsetIcones);

        Image img = obj.GetComponent<Image>();
        img.preserveAspect = true;
        img.raycastTarget = false;
        img.color = new Color(corIconesElementos.r, corIconesElementos.g, corIconesElementos.b, 0f);
        return img;
    }

    private void SortearElementosParaBotao()
    {
        List<Sprite> validos = ObterSpritesValidos();
        int total = validos.Count;
        if (total == 0) return;

        if (iconeEsquerda == null && iconeDireita == null)
        {
            PrepararIconesElementos();
        }

        if (total == 1)
        {
            AplicarSpritesNosIcones(validos[0], validos[0]);
            return;
        }

        if (baralhoIndices.Count < 2 || ContemIndiceForaDoLimite(total))
        {
            ReembaralharBaralho(total);
        }

        int idxEsq = baralhoIndices[0];
        int idxDir = baralhoIndices[1];
        baralhoIndices.RemoveRange(0, 2);

        ultimoParGlobalA = idxEsq;
        ultimoParGlobalB = idxDir;
        meuUltimoParA = idxEsq;
        meuUltimoParB = idxDir;

        AplicarSpritesNosIcones(validos[idxEsq], validos[idxDir]);
    }

    private void ReembaralharBaralho(int total)
    {
        baralhoIndices.Clear();
        for (int i = 0; i < total; i++)
        {
            baralhoIndices.Add(i);
        }

        for (int i = baralhoIndices.Count - 1; i > 0; i--)
        {
            int j = Random.Range(0, i + 1);
            int temp = baralhoIndices[i];
            baralhoIndices[i] = baralhoIndices[j];
            baralhoIndices[j] = temp;
        }

        if (baralhoIndices.Count >= 3 && EhParIndesejado(baralhoIndices[0], baralhoIndices[1]))
        {
            for (int k = 2; k < baralhoIndices.Count; k++)
            {
                if (!EhParIndesejado(baralhoIndices[0], baralhoIndices[k]))
                {
                    int temp = baralhoIndices[1];
                    baralhoIndices[1] = baralhoIndices[k];
                    baralhoIndices[k] = temp;
                    break;
                }
            }
        }
    }

    private bool EhParIndesejado(int a, int b)
    {
        bool igualGlobal = MesmoParNaoOrdenado(a, b, ultimoParGlobalA, ultimoParGlobalB);
        bool igualProprio = MesmoParNaoOrdenado(a, b, meuUltimoParA, meuUltimoParB);
        return igualGlobal || igualProprio;
    }

    private bool MesmoParNaoOrdenado(int a1, int b1, int a2, int b2)
    {
        if (a2 < 0 || b2 < 0) return false;
        return (a1 == a2 && b1 == b2) || (a1 == b2 && b1 == a2);
    }

    private bool ContemIndiceForaDoLimite(int total)
    {
        for (int i = 0; i < baralhoIndices.Count; i++)
        {
            if (baralhoIndices[i] < 0 || baralhoIndices[i] >= total)
            {
                return true;
            }
        }

        return false;
    }

    private List<Sprite> ObterSpritesValidos()
    {
        List<Sprite> lista = new List<Sprite>();
        if (spritesElementos == null) return lista;

        for (int i = 0; i < spritesElementos.Count; i++)
        {
            if (spritesElementos[i] != null)
            {
                lista.Add(spritesElementos[i]);
            }
        }

        return lista;
    }

    private void AplicarSpritesNosIcones(Sprite spriteEsq, Sprite spriteDir)
    {
        if (iconeEsquerda != null)
        {
            iconeEsquerda.sprite = spriteEsq;
        }

        if (iconeDireita != null)
        {
            iconeDireita.sprite = spriteDir;
        }
    }

    private void AtualizarAnimacaoIcones(float t)
    {
        if (iconeEsquerda == null && iconeDireita == null) return;

        float alvo = estaSelecionado ? 1f : 0f;
        progressoIcones = Mathf.Lerp(progressoIcones, alvo, t);

        float tempo = Time.unscaledTime * velocidadeFlutuacaoIcones;
        float flutuacaoEsq = Mathf.Sin(tempo) * amplitudeFlutuacaoIcones * progressoIcones;
        float flutuacaoDir = Mathf.Sin(tempo + 1.2f) * amplitudeFlutuacaoIcones * progressoIcones;

        AtualizarVisualIcone(iconeEsquerda, true, flutuacaoEsq);
        AtualizarVisualIcone(iconeDireita, false, flutuacaoDir);
    }

    private void AtualizarVisualIcone(Image icone, bool esquerda, float offsetYFlutuacao)
    {
        if (icone == null) return;

        bool deveAtivar = progressoIcones > 0.01f && icone.sprite != null;
        if (icone.gameObject.activeSelf != deveAtivar)
        {
            icone.gameObject.SetActive(deveAtivar);
        }

        if (!deveAtivar) return;

        RectTransform rt = icone.rectTransform;
        rt.localScale = Vector3.one * progressoIcones;

        if (iconesGeradosAutomaticamente)
        {
            rt.sizeDelta = new Vector2(tamanhoIcones, tamanhoIcones);
            rt.anchoredPosition = new Vector2(
                esquerda ? -distanciaDaBorda : distanciaDaBorda,
                alturaOffsetIcones + offsetYFlutuacao
            );
        }

        Color cor = corIconesElementos;
        cor.a *= progressoIcones;
        icone.color = cor;
    }

    private IEnumerator RotinaPunch()
    {
        float metade = Mathf.Max(0.02f, duracaoPunchSubmit * 0.5f);
        float tempo = 0f;
        float minimoRelativo = escalaAoClicar / Mathf.Max(0.01f, escalaSelecionado);

        while (tempo < metade)
        {
            tempo += Time.unscaledDeltaTime;
            float p = Mathf.Clamp01(tempo / metade);
            fatorPunch = Mathf.Lerp(1f, minimoRelativo, p);
            yield return null;
        }

        tempo = 0f;
        while (tempo < metade)
        {
            tempo += Time.unscaledDeltaTime;
            float p = Mathf.Clamp01(tempo / metade);
            fatorPunch = Mathf.Lerp(minimoRelativo, 1f, Mathf.SmoothStep(0f, 1f, p));
            yield return null;
        }

        fatorPunch = 1f;
        rotinaPunch = null;
    }

    private void AplicarEstadoImediato(bool selecionado)
    {
        estaSelecionado = selecionado;
        estaPressionado = false;
        fatorPunch = 1f;
        progressoIcones = selecionado ? 1f : 0f;

        if (alvoTransform != null)
        {
            alvoTransform.localScale = escalaOriginal * (selecionado ? escalaSelecionado : escalaNormal);
        }

        if (podeAnimarPosicao)
        {
            conteudoVisual.anchoredPosition = posicaoInicialVisual + new Vector2(selecionado ? deslocamentoXSelecionado : 0f, 0f);
        }

        if (animarCorFundo && imagemFundo != null)
        {
            imagemFundo.color = selecionado ? corFundoSelecionado : corFundoNormal;
        }

        if (animarCorTexto && textoBotao != null)
        {
            textoBotao.color = selecionado ? corTextoSelecionado : corTextoNormal;
        }

        AtualizarVisualIcone(iconeEsquerda, true, 0f);
        AtualizarVisualIcone(iconeDireita, false, 0f);
    }

    private void TocarSom(AudioClip clip)
    {
        if (audioSourceOpcional != null && clip != null)
        {
            audioSourceOpcional.PlayOneShot(clip);
        }
    }
}