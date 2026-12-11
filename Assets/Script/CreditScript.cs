using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

public class CreditScript : MonoBehaviour
{
    private enum EstadoCreditos
    {
        FadeInTitulo,
        RolandoCreditos,
        FadeInFinal,
        Concluido
    }

    [Header("Fase 1 - Titulo em Fade")]
    [SerializeField] private CanvasGroup grupoTitulo;
    [SerializeField, Min(0f)] private float atrasoAntesDoTitulo = 0.4f;
    [SerializeField, Min(0.05f)] private float duracaoFadeTitulo = 1.2f;
    [SerializeField, Min(0f)] private float tempoPausaAposTitulo = 1.5f;

    [Header("Fase 2 - Rolagem dos Creditos")]
    [SerializeField] private float scrollSpeed = 100f;
    [SerializeField] private float multiplicadorAceleracao = 4f;
    [SerializeField] private RectTransform alvoUltimoElementoScroll;
    [SerializeField] private float margemSaidaTopo = 40f;
    [SerializeField] private float alturaMaximaFallbackY = 2200f;

    [Header("Controles nos Creditos")]
    [SerializeField] private bool acelerarComXControle = true;
    [SerializeField] private bool voltarComBolinhaControle = true;
    [SerializeField, Min(0f)] private float atrasoMinimoParaVoltar = 0.4f;

    [Header("Fase 3 - Tela Final (Obrigado + Porcentagem)")]
    [SerializeField] private CanvasGroup grupoPainelFinal;
    [SerializeField, Min(0f)] private float pausaAntesDoFinal = 0.4f;
    [SerializeField, Min(0.05f)] private float duracaoFadeFinal = 1.2f;
    [SerializeField] private TMP_Text textoPorcentagemFinal;
    [SerializeField] private string formatoPorcentagem = "Conclusao na Estrada do Avatar: {0}%";

    [Header("Navegacao e Eventos")]
    [SerializeField] private string nomeCenaMenuPrincipal = "MainMenu";
    [SerializeField] private UnityEvent aoFinalizarCreditos;

    private RectTransform rectTransform;
    private RectTransform canvasRect;
    private TMP_Text[] textosNoAlvo;
    private Vector2 startPosition;
    private EstadoCreditos estadoAtual = EstadoCreditos.FadeInTitulo;
    private readonly Vector3[] cantosTemp = new Vector3[4];
    private float tempoInicioCreditos;
    private bool saindoParaMenu;

    private void Awake()
    {
        rectTransform = GetComponent<RectTransform>();
        if (rectTransform != null)
        {
            startPosition = rectTransform.anchoredPosition;
        }

        ResolverCanvasRaiz();
    }

    private void Start()
    {
        StartCredits();
    }

    private void Update()
    {
        if (saindoParaMenu) return;

        if (voltarComBolinhaControle && PressionouVoltarMenu())
        {
            MainMenu();
            return;
        }

        if (estadoAtual == EstadoCreditos.RolandoCreditos && EstaSegurandoAceleracao())
        {
            Time.timeScale = multiplicadorAceleracao;
        }
        else
        {
            Time.timeScale = 1f;
        }
    }

    public void StartCredits()
    {
        StopAllCoroutines();
        Time.timeScale = 1f;
        saindoParaMenu = false;
        tempoInicioCreditos = Time.unscaledTime;
        ResolverCanvasRaiz();

        if (rectTransform != null)
        {
            rectTransform.anchoredPosition = startPosition;
        }

        AtualizarPorcentagemFinal();
        PrepararEstadosIniciaisFade();
        StartCoroutine(RotinaCompletaCreditos());
    }

    public void AtualizarPorcentagemFinal()
    {
        if (textoPorcentagemFinal == null) return;

        int porcentagem = 0;
        DadosSlotLEGO slot = SaveSystemLEGO.ObterSlotAtivo();
        if (slot != null && slot.ocupado)
        {
            porcentagem = Mathf.Clamp(slot.porcentagemConclusao, 0, 100);
        }

        textoPorcentagemFinal.text = string.Format(formatoPorcentagem, porcentagem);
    }

    public void MainMenu()
    {
        if (saindoParaMenu) return;

        saindoParaMenu = true;
        Time.timeScale = 1f;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        SceneManager.LoadScene(nomeCenaMenuPrincipal);
    }

    private void OnDestroy()
    {
        Time.timeScale = 1f;
    }

    private bool EstaSegurandoAceleracao()
    {
        if (Mouse.current != null && Mouse.current.leftButton.isPressed)
        {
            return true;
        }

        if (Touchscreen.current != null && Touchscreen.current.primaryTouch.press.isPressed)
        {
            return true;
        }

        if (Keyboard.current != null && Keyboard.current.spaceKey.isPressed)
        {
            return true;
        }

        if (acelerarComXControle)
        {
            var gamepads = Gamepad.all;
            for (int i = 0; i < gamepads.Count; i++)
            {
                if (gamepads[i] != null && gamepads[i].buttonSouth.isPressed)
                {
                    return true;
                }
            }
        }

        return false;
    }

    private bool PressionouVoltarMenu()
    {
        if (Time.unscaledTime - tempoInicioCreditos < atrasoMinimoParaVoltar)
        {
            return false;
        }

        if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            return true;
        }

        var gamepads = Gamepad.all;
        for (int i = 0; i < gamepads.Count; i++)
        {
            if (gamepads[i] != null && gamepads[i].buttonEast.wasPressedThisFrame)
            {
                return true;
            }
        }

        return false;
    }

    private void ResolverCanvasRaiz()
    {
        Canvas canvasPai = GetComponentInParent<Canvas>();
        if (canvasPai != null && canvasPai.rootCanvas != null)
        {
            canvasRect = canvasPai.rootCanvas.GetComponent<RectTransform>();
        }
    }

    private void PrepararMalhasDeTextoDoAlvo()
    {
        if (alvoUltimoElementoScroll == null)
        {
            textosNoAlvo = null;
            return;
        }

        textosNoAlvo = alvoUltimoElementoScroll.GetComponentsInChildren<TMP_Text>(false);
        for (int i = 0; i < textosNoAlvo.Length; i++)
        {
            if (textosNoAlvo[i] != null)
            {
                textosNoAlvo[i].ForceMeshUpdate(true, true);
            }
        }
    }

    private void PrepararEstadosIniciaisFade()
    {
        if (grupoTitulo != null)
        {
            grupoTitulo.alpha = 0f;
            grupoTitulo.interactable = false;
            grupoTitulo.blocksRaycasts = false;
        }

        if (grupoPainelFinal != null)
        {
            grupoPainelFinal.alpha = 0f;
            grupoPainelFinal.interactable = false;
            grupoPainelFinal.blocksRaycasts = false;
        }
    }

    private IEnumerator RotinaCompletaCreditos()
    {
        estadoAtual = EstadoCreditos.FadeInTitulo;

        if (grupoTitulo != null)
        {
            if (atrasoAntesDoTitulo > 0f)
            {
                yield return new WaitForSecondsRealtime(atrasoAntesDoTitulo);
            }

            yield return StartCoroutine(RotinaFadeCanvasGroup(grupoTitulo, 0f, 1f, duracaoFadeTitulo));

            if (tempoPausaAposTitulo > 0f)
            {
                yield return new WaitForSecondsRealtime(tempoPausaAposTitulo);
            }
        }

        Canvas.ForceUpdateCanvases();
        PrepararMalhasDeTextoDoAlvo();
        estadoAtual = EstadoCreditos.RolandoCreditos;

        while (!TerminouDeRolar())
        {
            if (rectTransform != null)
            {
                rectTransform.anchoredPosition += Vector2.up * (scrollSpeed * Time.deltaTime);
            }

            yield return null;
        }

        Time.timeScale = 1f;
        estadoAtual = EstadoCreditos.FadeInFinal;

        if (pausaAntesDoFinal > 0f)
        {
            yield return new WaitForSecondsRealtime(pausaAntesDoFinal);
        }

        if (grupoPainelFinal != null)
        {
            yield return StartCoroutine(RotinaFadeCanvasGroup(grupoPainelFinal, 0f, 1f, duracaoFadeFinal));
            grupoPainelFinal.interactable = true;
            grupoPainelFinal.blocksRaycasts = true;
        }

        estadoAtual = EstadoCreditos.Concluido;
        aoFinalizarCreditos?.Invoke();
    }

    private bool TerminouDeRolar()
    {
        if (alvoUltimoElementoScroll != null && canvasRect != null)
        {
            float menorYLocal = float.MaxValue;

            alvoUltimoElementoScroll.GetWorldCorners(cantosTemp);
            for (int i = 0; i < 4; i++)
            {
                float yCanto = canvasRect.InverseTransformPoint(cantosTemp[i]).y;
                if (yCanto < menorYLocal)
                {
                    menorYLocal = yCanto;
                }
            }

            if (textosNoAlvo != null)
            {
                for (int i = 0; i < textosNoAlvo.Length; i++)
                {
                    TMP_Text tmp = textosNoAlvo[i];
                    if (tmp == null || !tmp.gameObject.activeInHierarchy) continue;

                    Bounds limites = tmp.textBounds;
                    if (limites.size.sqrMagnitude <= 0.0001f) continue;

                    Vector3 pontoBaseMundo = tmp.rectTransform.TransformPoint(new Vector3(0f, limites.min.y, 0f));
                    float yTexto = canvasRect.InverseTransformPoint(pontoBaseMundo).y;
                    if (yTexto < menorYLocal)
                    {
                        menorYLocal = yTexto;
                    }
                }
            }

            return menorYLocal >= canvasRect.rect.yMax + margemSaidaTopo;
        }

        return rectTransform != null && rectTransform.anchoredPosition.y >= alturaMaximaFallbackY;
    }

    private IEnumerator RotinaFadeCanvasGroup(CanvasGroup grupo, float inicio, float fim, float duracao)
    {
        if (grupo == null) yield break;

        if (duracao <= 0f)
        {
            grupo.alpha = fim;
            yield break;
        }

        float tempo = 0f;
        grupo.alpha = inicio;

        while (tempo < duracao)
        {
            tempo += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(tempo / duracao);
            grupo.alpha = Mathf.Lerp(inicio, fim, Mathf.SmoothStep(0f, 1f, t));
            yield return null;
        }

        grupo.alpha = fim;
    }
}