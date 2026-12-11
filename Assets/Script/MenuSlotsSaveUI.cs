using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

[Serializable]
public class CardSlotSaveUI
{
    public TMP_Text textoTituloSlot;
    public TMP_Text textoNomeFase;
    public TMP_Text textoPorcentagem;
    public TMP_Text textoCoracoes;
    public Button botaoJogar;
    public Button botaoApagar;
    public GameObject grupoConteudoOcupado;
    public GameObject grupoConteudoVazio;
}

public class MenuSlotsSaveUI : MonoBehaviour
{
    [Header("Paineis do Menu")]
    [SerializeField] private GameObject painelMenuPrincipal;
    [SerializeField] private GameObject painelSlotsSave;
    [SerializeField] private bool esconderPaineisAoIniciarJogo = true;

    [Header("Navegacao no Controle (Gamepad)")]
    [SerializeField] private GameObject botaoMenuPrincipalAoVoltar;
    [SerializeField] private GameObject botaoPadraoConfirmarApagar;
    [SerializeField] private bool permitirVoltarComBotaoCancelar = true;

    [Header("Cards dos 4 Slots")]
    [SerializeField] private CardSlotSaveUI[] cardsSlots = new CardSlotSaveUI[SaveSystemLEGO.TotalSlots];

    [Header("Configuracao de Novo Jogo")]
    [SerializeField] private string nomeCenaNovoJogo = "Tutorial";
    [SerializeField] private string nomeFaseNovoJogo = "Estrada do Avatar";
    [SerializeField, Min(1)] private int totalCoracoesFaseInicial = 4;

    [Header("Textos e Formatos")]
    [SerializeField] private string formatoTituloSlot = "Slot {0}";
    [SerializeField] private string textoSlotVazio = "Novo Jogo";
    [SerializeField] private string formatoPorcentagem = "{0}%";
    [SerializeField] private string formatoCoracoes = "Coracoes: {0}/{1}";

    [Header("Confirmacao de Exclusao (Opcional)")]
    [SerializeField] private GameObject painelConfirmarApagar;
    [SerializeField] private TMP_Text textoConfirmarApagar;
    [SerializeField] private string formatoConfirmarApagar = "Apagar o progresso do Slot {0}?";

    [Header("Animacao do Menu Antigo / Transicao")]
    [SerializeField] private bool usarAnimacaoDoMenuAntigo = true;
    [SerializeField] private UnityEvent aoConfirmarSlotParaJogar;
    [SerializeField] private CanvasGroup telaFadePretoMenu;
    [SerializeField, Min(0.05f)] private float duracaoFadeSaida = 0.6f;

    private int indiceSlotParaApagar = -1;
    private bool carregandoCena;
    private Coroutine rotinaSelecaoUI;

    private GameObject AlvoPainelSlots => painelSlotsSave != null ? painelSlotsSave : gameObject;

    private void Awake()
    {
        ConfigurarListenersBotoes();
    }

    private void OnEnable()
    {
        Time.timeScale = 1f;
        carregandoCena = false;

        if (painelConfirmarApagar != null)
        {
            painelConfirmarApagar.SetActive(false);
        }

        AtualizarTodosOsCards();
        SelecionarAposUmFrame(ObterPrimeiroBotaoSlotValido(SaveSystemLEGO.SlotAtivo));
    }

    private void Update()
    {
        if (carregandoCena || !AlvoPainelSlots.activeInHierarchy) return;

        if (permitirVoltarComBotaoCancelar && PressionouCancelar())
        {
            if (painelConfirmarApagar != null && painelConfirmarApagar.activeInHierarchy)
            {
                CancelarApagarSlot();
            }
            else
            {
                FecharPainelSlots();
            }
            return;
        }

        GarantirFocoParaControle();
    }

    public void AbrirPainelSlots()
    {
        if (carregandoCena) return;

        if (painelMenuPrincipal != null)
        {
            painelMenuPrincipal.SetActive(false);
        }

        AlvoPainelSlots.SetActive(true);
        AtualizarTodosOsCards();
        SelecionarAposUmFrame(ObterPrimeiroBotaoSlotValido(SaveSystemLEGO.SlotAtivo));
    }

    public void FecharPainelSlots()
    {
        if (carregandoCena) return;

        FecharPopupApagarSemFocar();
        AlvoPainelSlots.SetActive(false);

        if (painelMenuPrincipal != null)
        {
            painelMenuPrincipal.SetActive(true);
        }

        SelecionarImediato(ObterBotaoMenuPrincipal());
    }

    public void AtualizarTodosOsCards()
    {
        DadosSlotLEGO[] slots = SaveSystemLEGO.ObterTodosOsSlots();
        int limite = Mathf.Min(cardsSlots.Length, slots.Length);

        for (int i = 0; i < limite; i++)
        {
            CardSlotSaveUI card = cardsSlots[i];
            DadosSlotLEGO dados = slots[i];
            if (card == null || dados == null) continue;

            if (card.textoTituloSlot != null)
            {
                card.textoTituloSlot.text = string.Format(formatoTituloSlot, i + 1);
            }

            bool ocupado = dados.ocupado;

            if (card.grupoConteudoOcupado != null)
            {
                card.grupoConteudoOcupado.SetActive(ocupado);
            }

            if (card.grupoConteudoVazio != null)
            {
                card.grupoConteudoVazio.SetActive(!ocupado);
            }

            if (card.botaoApagar != null)
            {
                card.botaoApagar.gameObject.SetActive(ocupado);
            }

            if (ocupado)
            {
                if (card.textoNomeFase != null)
                {
                    card.textoNomeFase.text = string.IsNullOrWhiteSpace(dados.nomeFaseAtual)
                        ? nomeFaseNovoJogo
                        : dados.nomeFaseAtual;
                }

                if (card.textoPorcentagem != null)
                {
                    card.textoPorcentagem.text = string.Format(formatoPorcentagem, dados.porcentagemConclusao);
                }

                if (card.textoCoracoes != null)
                {
                    card.textoCoracoes.text = string.Format(
                        formatoCoracoes,
                        dados.QuantidadeCoracoesColetados,
                        dados.totalCoracoesFase
                    );
                }
            }
            else
            {
                if (card.textoNomeFase != null)
                {
                    card.textoNomeFase.text = textoSlotVazio;
                }

                if (card.textoPorcentagem != null)
                {
                    card.textoPorcentagem.text = "";
                }

                if (card.textoCoracoes != null)
                {
                    card.textoCoracoes.text = "";
                }
            }
        }
    }

    public void AoClicarJogarSlot(int indiceSlot)
    {
        if (carregandoCena) return;

        int idx = Mathf.Clamp(indiceSlot, 0, SaveSystemLEGO.TotalSlots - 1);
        DadosSlotLEGO dados = SaveSystemLEGO.ObterSlot(idx);

        string cenaDestino;
        if (dados != null && dados.ocupado)
        {
            SaveSystemLEGO.SelecionarSlot(idx);
            cenaDestino = string.IsNullOrWhiteSpace(dados.nomeCenaAtual) ? nomeCenaNovoJogo : dados.nomeCenaAtual;
        }
        else
        {
            SaveSystemLEGO.PrepararNovoJogoNoSlot(idx, nomeCenaNovoJogo, nomeFaseNovoJogo, totalCoracoesFaseInicial);
            cenaDestino = nomeCenaNovoJogo;
        }

        FecharPopupApagarSemFocar();
        carregandoCena = true;

        if (EventSystem.current != null)
        {
            EventSystem.current.SetSelectedGameObject(null);
        }

        if (usarAnimacaoDoMenuAntigo)
        {
            if (esconderPaineisAoIniciarJogo)
            {
                if (painelMenuPrincipal != null)
                {
                    painelMenuPrincipal.SetActive(false);
                }

                AlvoPainelSlots.SetActive(false);
            }

            aoConfirmarSlotParaJogar?.Invoke();
            return;
        }

        StartCoroutine(RotinaCarregarCena(cenaDestino));
    }

    public void AoClicarApagarSlot(int indiceSlot)
    {
        if (carregandoCena) return;

        int idx = Mathf.Clamp(indiceSlot, 0, SaveSystemLEGO.TotalSlots - 1);
        indiceSlotParaApagar = idx;

        if (painelConfirmarApagar != null)
        {
            if (textoConfirmarApagar != null)
            {
                textoConfirmarApagar.text = string.Format(formatoConfirmarApagar, idx + 1);
            }

            painelConfirmarApagar.SetActive(true);
            SelecionarAposUmFrame(ObterBotaoConfirmarApagar());
            return;
        }

        ConfirmarApagarSlot();
    }

    public void ConfirmarApagarSlot()
    {
        int indiceRetorno = indiceSlotParaApagar >= 0 ? indiceSlotParaApagar : 0;

        if (indiceSlotParaApagar >= 0)
        {
            SaveSystemLEGO.ApagarSlot(indiceSlotParaApagar);
            indiceSlotParaApagar = -1;
        }

        if (painelConfirmarApagar != null)
        {
            painelConfirmarApagar.SetActive(false);
        }

        AtualizarTodosOsCards();
        SelecionarAposUmFrame(ObterPrimeiroBotaoSlotValido(indiceRetorno));
    }

    public void CancelarApagarSlot()
    {
        int indiceRetorno = indiceSlotParaApagar >= 0 ? indiceSlotParaApagar : 0;
        FecharPopupApagarSemFocar();
        SelecionarAposUmFrame(ObterPrimeiroBotaoSlotValido(indiceRetorno));
    }

    private void FecharPopupApagarSemFocar()
    {
        indiceSlotParaApagar = -1;
        if (painelConfirmarApagar != null)
        {
            painelConfirmarApagar.SetActive(false);
        }
    }

    private void ConfigurarListenersBotoes()
    {
        if (cardsSlots == null) return;

        for (int i = 0; i < cardsSlots.Length; i++)
        {
            CardSlotSaveUI card = cardsSlots[i];
            if (card == null) continue;

            int indiceCapturado = i;

            if (card.botaoJogar != null)
            {
                card.botaoJogar.onClick.RemoveAllListeners();
                card.botaoJogar.onClick.AddListener(() => AoClicarJogarSlot(indiceCapturado));
            }

            if (card.botaoApagar != null)
            {
                card.botaoApagar.onClick.RemoveAllListeners();
                card.botaoApagar.onClick.AddListener(() => AoClicarApagarSlot(indiceCapturado));
            }
        }
    }

    private void GarantirFocoParaControle()
    {
        if (EventSystem.current == null) return;

        GameObject atual = EventSystem.current.currentSelectedGameObject;
        if (atual != null && atual.activeInHierarchy) return;

        if (!PressionouDirecionalNoControleOuTeclado()) return;

        if (painelConfirmarApagar != null && painelConfirmarApagar.activeInHierarchy)
        {
            SelecionarImediato(ObterBotaoConfirmarApagar());
        }
        else
        {
            SelecionarImediato(ObterPrimeiroBotaoSlotValido(SaveSystemLEGO.SlotAtivo));
        }
    }

    private bool PressionouDirecionalNoControleOuTeclado()
    {
        var gamepads = Gamepad.all;
        for (int i = 0; i < gamepads.Count; i++)
        {
            Gamepad g = gamepads[i];
            if (g == null) continue;

            if (g.dpad.ReadValue().sqrMagnitude > 0.1f || g.leftStick.ReadValue().sqrMagnitude > 0.25f)
            {
                return true;
            }
        }

        if (Keyboard.current != null)
        {
            if (Keyboard.current.upArrowKey.wasPressedThisFrame ||
                Keyboard.current.downArrowKey.wasPressedThisFrame ||
                Keyboard.current.leftArrowKey.wasPressedThisFrame ||
                Keyboard.current.rightArrowKey.wasPressedThisFrame ||
                Keyboard.current.wKey.wasPressedThisFrame ||
                Keyboard.current.sKey.wasPressedThisFrame ||
                Keyboard.current.aKey.wasPressedThisFrame ||
                Keyboard.current.dKey.wasPressedThisFrame)
            {
                return true;
            }
        }

        return false;
    }

    private bool PressionouCancelar()
    {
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

    private GameObject ObterPrimeiroBotaoSlotValido(int indicePreferido)
    {
        if (cardsSlots == null || cardsSlots.Length == 0) return null;

        if (indicePreferido >= 0 && indicePreferido < cardsSlots.Length)
        {
            CardSlotSaveUI preferido = cardsSlots[indicePreferido];
            if (preferido != null &&
                preferido.botaoJogar != null &&
                preferido.botaoJogar.gameObject.activeInHierarchy &&
                preferido.botaoJogar.interactable)
            {
                return preferido.botaoJogar.gameObject;
            }
        }

        for (int i = 0; i < cardsSlots.Length; i++)
        {
            CardSlotSaveUI card = cardsSlots[i];
            if (card != null &&
                card.botaoJogar != null &&
                card.botaoJogar.gameObject.activeInHierarchy &&
                card.botaoJogar.interactable)
            {
                return card.botaoJogar.gameObject;
            }
        }

        return null;
    }

    private GameObject ObterBotaoConfirmarApagar()
    {
        if (botaoPadraoConfirmarApagar != null && botaoPadraoConfirmarApagar.activeInHierarchy)
        {
            return botaoPadraoConfirmarApagar;
        }

        if (painelConfirmarApagar != null)
        {
            Button btn = painelConfirmarApagar.GetComponentInChildren<Button>(false);
            if (btn != null) return btn.gameObject;
        }

        return null;
    }

    private GameObject ObterBotaoMenuPrincipal()
    {
        if (botaoMenuPrincipalAoVoltar != null && botaoMenuPrincipalAoVoltar.activeInHierarchy)
        {
            return botaoMenuPrincipalAoVoltar;
        }

        if (painelMenuPrincipal != null)
        {
            Button btn = painelMenuPrincipal.GetComponentInChildren<Button>(false);
            if (btn != null) return btn.gameObject;
        }

        return null;
    }

    private void SelecionarAposUmFrame(GameObject alvo)
    {
        if (alvo == null || EventSystem.current == null) return;

        if (!isActiveAndEnabled)
        {
            SelecionarImediato(alvo);
            return;
        }

        if (rotinaSelecaoUI != null)
        {
            StopCoroutine(rotinaSelecaoUI);
        }

        rotinaSelecaoUI = StartCoroutine(RotinaSelecionarUI(alvo));
    }

    private IEnumerator RotinaSelecionarUI(GameObject alvo)
    {
        if (EventSystem.current != null)
        {
            EventSystem.current.SetSelectedGameObject(null);
        }

        yield return null;

        SelecionarImediato(alvo);
        rotinaSelecaoUI = null;
    }

    private void SelecionarImediato(GameObject alvo)
    {
        if (alvo == null || !alvo.activeInHierarchy || EventSystem.current == null) return;

        EventSystem.current.SetSelectedGameObject(null);
        EventSystem.current.SetSelectedGameObject(alvo);
    }

    private IEnumerator RotinaCarregarCena(string nomeCena)
    {
        Time.timeScale = 1f;

        if (esconderPaineisAoIniciarJogo && painelMenuPrincipal != null)
        {
            painelMenuPrincipal.SetActive(false);
        }

        if (telaFadePretoMenu != null)
        {
            telaFadePretoMenu.blocksRaycasts = true;
            float inicial = telaFadePretoMenu.alpha;
            float tempo = 0f;

            while (tempo < duracaoFadeSaida)
            {
                tempo += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(tempo / duracaoFadeSaida);
                telaFadePretoMenu.alpha = Mathf.Lerp(inicial, 1f, Mathf.SmoothStep(0f, 1f, t));
                yield return null;
            }

            telaFadePretoMenu.alpha = 1f;
        }

        SceneManager.LoadScene(nomeCena);
    }
}