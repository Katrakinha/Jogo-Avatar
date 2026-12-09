using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class ComandoTutorialUI : MonoBehaviour
{
    [Header("Referencias do Prefab")]
    [SerializeField] private RectTransform containerIcone;
    [SerializeField] private LayoutElement layoutElementIcone;
    [SerializeField] private TMP_Text textoComando;
    [SerializeField] private CanvasGroup canvasGroup;
    [SerializeField] private RectTransform alvoEscala;

    [Header("Feedback ao Apertar / Mexer")]
    [SerializeField, Range(0.2f, 1f)] private float alphaNormal = 0.78f;
    [SerializeField, Range(0.5f, 1f)] private float alphaPressionado = 1f;
    [SerializeField] private float escalaNormal = 1f;
    [SerializeField] private float escalaPressionado = 1.1f;
    [SerializeField] private Color corTextoNormal = new Color(0.88f, 0.92f, 0.96f, 1f);
    [SerializeField] private Color corTextoPressionado = Color.white;
    [SerializeField] private float velocidadeTransicao = 16f;
    [SerializeField] private Vector2 tamanhoPadraoIcone = new Vector2(56f, 56f);

    private MapeamentoComandoHUD mapeamentoAtual;
    private GameObject iconeInstanciado;
    private RectTransform rectProprio;
    private float fatorDestaque;

    public AcaoTutorialHUD AcaoAtual => mapeamentoAtual != null ? mapeamentoAtual.acao : AcaoTutorialHUD.Mover;

    private void Awake()
    {
        rectProprio = GetComponent<RectTransform>();

        if (canvasGroup == null)
        {
            canvasGroup = GetComponent<CanvasGroup>();
        }

        if (alvoEscala == null)
        {
            alvoEscala = rectProprio;
        }

        if (layoutElementIcone == null && containerIcone != null)
        {
            layoutElementIcone = containerIcone.GetComponent<LayoutElement>();
        }
    }

    private void OnEnable()
    {
        if (InputDeviceDetector.Instance != null)
        {
            InputDeviceDetector.Instance.AoTrocarDispositivo += AtualizarIconePorDispositivo;
        }
    }

    private void OnDisable()
    {
        if (InputDeviceDetector.Instance != null)
        {
            InputDeviceDetector.Instance.AoTrocarDispositivo -= AtualizarIconePorDispositivo;
        }
    }

    public void Configurar(MapeamentoComandoHUD mapeamento, string textoCustomizado = null)
    {
        mapeamentoAtual = mapeamento;

        if (textoComando != null)
        {
            if (!string.IsNullOrEmpty(textoCustomizado))
            {
                textoComando.text = textoCustomizado;
            }
            else if (mapeamentoAtual != null)
            {
                textoComando.text = mapeamentoAtual.textoPadrao;
            }
        }

        GarantirInputHabilitado(mapeamentoAtual?.inputAction);
        GarantirInputHabilitado(mapeamentoAtual?.inputActionSecundaria);

        TipoDispositivo dispositivoAtual = InputDeviceDetector.Instance != null
            ? InputDeviceDetector.Instance.DispositivoAtual
            : TipoDispositivo.TecladoMouse;

        AtualizarIconePorDispositivo(dispositivoAtual);
        AplicarVisualImediato(0f);
    }

    private void Update()
    {
        if (mapeamentoAtual == null) return;

        bool ativoAgora = EstaInputAtivo();
        float alvo = ativoAgora ? 1f : 0f;
        fatorDestaque = Mathf.Lerp(fatorDestaque, alvo, Time.unscaledDeltaTime * velocidadeTransicao);

        AplicarVisualImediato(fatorDestaque);
    }

    private void AtualizarIconePorDispositivo(TipoDispositivo dispositivo)
    {
        if (mapeamentoAtual == null || containerIcone == null) return;

        if (iconeInstanciado != null)
        {
            Destroy(iconeInstanciado);
            iconeInstanciado = null;
        }

        GameObject prefabEscolhido = mapeamentoAtual.ObterPrefab(dispositivo);
        Vector2 tamanhoAlvo = tamanhoPadraoIcone;

        if (prefabEscolhido != null)
        {
            iconeInstanciado = Instantiate(prefabEscolhido, containerIcone, false);

            RectTransform rtIcone = iconeInstanciado.GetComponent<RectTransform>();
            if (rtIcone != null)
            {
                rtIcone.anchorMin = new Vector2(0.5f, 0.5f);
                rtIcone.anchorMax = new Vector2(0.5f, 0.5f);
                rtIcone.pivot = new Vector2(0.5f, 0.5f);
                rtIcone.anchoredPosition = Vector2.zero;
                rtIcone.localScale = Vector3.one;

                if (rtIcone.sizeDelta.x > 1f && rtIcone.sizeDelta.y > 1f)
                {
                    tamanhoAlvo = rtIcone.sizeDelta;
                }
            }
        }

        AplicarTamanhoSlotIcone(tamanhoAlvo);

        if (rectProprio != null)
        {
            LayoutRebuilder.ForceRebuildLayoutImmediate(rectProprio);
        }

        if (BarraTutorialHUD.Instance != null)
        {
            BarraTutorialHUD.Instance.AtualizarLayout();
        }
    }

    private void AplicarTamanhoSlotIcone(Vector2 tamanho)
    {
        if (containerIcone != null)
        {
            containerIcone.sizeDelta = tamanho;
        }

        if (layoutElementIcone != null)
        {
            layoutElementIcone.minWidth = tamanho.x;
            layoutElementIcone.preferredWidth = tamanho.x;
            layoutElementIcone.minHeight = tamanho.y;
            layoutElementIcone.preferredHeight = tamanho.y;
        }
    }

    private void GarantirInputHabilitado(InputActionReference referencia)
    {
        if (referencia != null && referencia.action != null && !referencia.action.enabled)
        {
            referencia.action.Enable();
        }
    }

    private bool EstaInputAtivo()
    {
        if (VerificarAcao(mapeamentoAtual.inputAction, mapeamentoAtual.tipoLeitura, mapeamentoAtual.zonaMorta))
        {
            return true;
        }

        if (VerificarAcao(mapeamentoAtual.inputActionSecundaria, mapeamentoAtual.tipoLeitura, mapeamentoAtual.zonaMorta))
        {
            return true;
        }

        return false;
    }

    private bool VerificarAcao(InputActionReference referencia, TipoLeituraInputHUD tipo, float zonaMorta)
    {
        if (referencia == null || referencia.action == null || !referencia.action.enabled)
        {
            return false;
        }

        InputAction action = referencia.action;

        switch (tipo)
        {
            case TipoLeituraInputHUD.Analogico2D:
                Vector2 v2 = action.ReadValue<Vector2>();
                return v2.sqrMagnitude >= (zonaMorta * zonaMorta);

            case TipoLeituraInputHUD.Eixo1D:
                float eixo = action.ReadValue<float>();
                return Mathf.Abs(eixo) >= zonaMorta;

            default:
                return action.IsPressed();
        }
    }

    private void AplicarVisualImediato(float t)
    {
        if (canvasGroup != null)
        {
            canvasGroup.alpha = Mathf.Lerp(alphaNormal, alphaPressionado, t);
        }

        if (alvoEscala != null)
        {
            float escala = Mathf.Lerp(escalaNormal, escalaPressionado, t);
            alvoEscala.localScale = new Vector3(escala, escala, 1f);
        }

        if (textoComando != null)
        {
            textoComando.color = Color.Lerp(corTextoNormal, corTextoPressionado, t);
        }
    }
}