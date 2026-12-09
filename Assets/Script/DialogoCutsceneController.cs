using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public enum PersonagemDialogo
{
    Aang,
    Katara,
    Roku,
    Outro
}

[Serializable]
public class PerfilPersonagemDialogo
{
    public PersonagemDialogo personagem;
    public string nomeExibicao;
    public Color corNome = Color.white;
    public Sprite retrato;
}

[Serializable]
public class FalaDialogo
{
    public PersonagemDialogo quemFala = PersonagemDialogo.Roku;
    public string nomeCustomizado;
    public Sprite retratoCustomizado;
    [TextArea(2, 5)]
    public string texto;
    public float atrasoAntesDeMostrar = 0f;

    [Header("Animacoes desta Caixa (Nome do Estado no Animator Base)")]
    public string estadoAnimacaoAang;
    public string estadoAnimacaoKatara;
    public string estadoAnimacaoRoku;
    public bool manterAnimacaoAnteriorSeVazio = false;
}

public class DialogoCutsceneController : MonoBehaviour
{
    public static DialogoCutsceneController Instance { get; private set; }

    public event Action AoIniciarDialogo;
    public event Action<int, FalaDialogo> AoExibirFala;
    public event Action AoFinalizarDialogo;

    [Header("Referencias de UI")]
    [SerializeField] private CanvasGroup canvasGroupCaixa;
    [SerializeField] private TMP_Text textoNome;
    [SerializeField] private TMP_Text textoFala;
    [SerializeField] private GameObject containerRetrato;
    [SerializeField] private Image imagemRetrato;
    [SerializeField] private GameObject indicadorAvancar;

    [Header("Animadores Vinculados as Falas")]
    [SerializeField] private Animator animatorAang;
    [SerializeField] private Animator animatorKatara;
    [SerializeField] private Animator animatorRoku;
    [SerializeField] private string estadoIdleAang = "Idle";
    [SerializeField] private string estadoIdleKatara = "Idle";
    [SerializeField] private string estadoIdleRoku = "Idle";
    [SerializeField] private float duracaoCorteAnimacao = 0.12f;
    [SerializeField] private bool restaurarIdleAoFinalizarDialogo = true;

    [Header("Perfis Padrao (Aang, Katara e Roku)")]
    [SerializeField] private List<PerfilPersonagemDialogo> perfisPersonagens = new List<PerfilPersonagemDialogo>
    {
        new PerfilPersonagemDialogo { personagem = PersonagemDialogo.Aang, nomeExibicao = "Aang", corNome = new Color(1f, 0.78f, 0.25f, 1f) },
        new PerfilPersonagemDialogo { personagem = PersonagemDialogo.Katara, nomeExibicao = "Katara", corNome = new Color(0.35f, 0.78f, 1f, 1f) },
        new PerfilPersonagemDialogo { personagem = PersonagemDialogo.Roku, nomeExibicao = "Avatar Roku", corNome = new Color(0.55f, 0.98f, 0.95f, 1f) }
    };

    [Header("Input de Avanco")]
    [SerializeField] private InputActionReference controleAvancar;
    [SerializeField] private bool usarTeclasEControleBackup = true;
    [SerializeField] private float delayMinimoPorFala = 0.18f;

    [Header("Digitacao e Animacao")]
    [SerializeField] private float caracteresPorSegundo = 45f;
    [SerializeField] private float duracaoFadeCaixa = 0.25f;
    [SerializeField] private bool usarTempoNaoEscalado = true;
    [SerializeField] private float velocidadePulsoIndicador = 5f;
    [SerializeField] private float amplitudePulsoIndicador = 5f;

    [Header("Audio (Opcional)")]
    [SerializeField] private AudioSource audioSource;
    [SerializeField] private AudioClip somAvancarFala;

    [Header("Teste Rapido no Inspector")]
    [SerializeField] private List<FalaDialogo> falasDeTeste = new List<FalaDialogo>
    {
        new FalaDialogo { quemFala = PersonagemDialogo.Katara, texto = "Aang... onde estamos? Que lugar e esse?" },
        new FalaDialogo { quemFala = PersonagemDialogo.Aang, texto = "E o plano espiritual... mas eu nao entendo como voce veio parar aqui comigo!" },
        new FalaDialogo { quemFala = PersonagemDialogo.Roku, texto = "O vinculo entre voces puxou a Katara junto, Aang. Enquanto seu chi estiver bloqueado, voces precisarao um do outro para abrir este caminho." }
    };

    private Coroutine rotinaDialogo;
    private RectTransform rectIndicador;
    private Vector2 posicaoBaseIndicador;
    private bool dialogoAtivo;
    private bool botaoEstavaPressionado;

    private bool aangEmAnimacaoDeFala;
    private bool kataraEmAnimacaoDeFala;
    private bool rokuEmAnimacaoDeFala;
    private int hashRetornoAang;
    private int hashRetornoKatara;
    private int hashRetornoRoku;

    public bool DialogoAtivo => dialogoAtivo;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;

        if (indicadorAvancar != null)
        {
            rectIndicador = indicadorAvancar.GetComponent<RectTransform>();
            if (rectIndicador != null)
            {
                posicaoBaseIndicador = rectIndicador.anchoredPosition;
            }
            indicadorAvancar.SetActive(false);
        }

        if (canvasGroupCaixa != null)
        {
            canvasGroupCaixa.interactable = false;
            canvasGroupCaixa.blocksRaycasts = false;
            canvasGroupCaixa.alpha = 0f;
            canvasGroupCaixa.gameObject.SetActive(false);
        }
    }

    private void OnEnable()
    {
        if (controleAvancar != null && controleAvancar.action != null && !controleAvancar.action.enabled)
        {
            controleAvancar.action.Enable();
        }
    }

    private void Update()
    {
        if (indicadorAvancar != null && indicadorAvancar.activeSelf && rectIndicador != null)
        {
            float tempo = usarTempoNaoEscalado ? Time.unscaledTime : Time.time;
            float offset = Mathf.Sin(tempo * velocidadePulsoIndicador) * amplitudePulsoIndicador;
            rectIndicador.anchoredPosition = posicaoBaseIndicador + new Vector2(0f, offset);
        }
    }

    public void TocarAnimacaoAang(string nomeEstado)
    {
        if (string.IsNullOrWhiteSpace(nomeEstado)) return;
        AtualizarAnimacaoPersonagem(
            animatorAang,
            "Aang",
            nomeEstado,
            estadoIdleAang,
            true,
            ref aangEmAnimacaoDeFala,
            ref hashRetornoAang);
    }

    public void TocarAnimacaoKatara(string nomeEstado)
    {
        if (string.IsNullOrWhiteSpace(nomeEstado)) return;
        AtualizarAnimacaoPersonagem(
            animatorKatara,
            "Katara",
            nomeEstado,
            estadoIdleKatara,
            true,
            ref kataraEmAnimacaoDeFala,
            ref hashRetornoKatara);
    }

    public void TocarAnimacaoRoku(string nomeEstado)
    {
        if (string.IsNullOrWhiteSpace(nomeEstado)) return;
        AtualizarAnimacaoPersonagem(
            ObterAnimatorRoku(),
            "Roku",
            nomeEstado,
            estadoIdleRoku,
            true,
            ref rokuEmAnimacaoDeFala,
            ref hashRetornoRoku);
    }

    public void TocarAnimacaoTodos(string estadoAang, string estadoKatara, string estadoRoku)
    {
        TocarAnimacaoAang(estadoAang);
        TocarAnimacaoKatara(estadoKatara);
        TocarAnimacaoRoku(estadoRoku);
    }

    public Coroutine ReproduzirDialogo(IList<FalaDialogo> falas, Action<int, FalaDialogo> aoComecarFala = null)
    {
        if (falas == null || falas.Count == 0)
        {
            return null;
        }

        if (rotinaDialogo != null)
        {
            StopCoroutine(rotinaDialogo);
        }

        rotinaDialogo = StartCoroutine(RotinaDialogo(falas, aoComecarFala));
        return rotinaDialogo;
    }

    public void EncerrarImediatamente()
    {
        if (rotinaDialogo != null)
        {
            StopCoroutine(rotinaDialogo);
            rotinaDialogo = null;
        }

        if (restaurarIdleAoFinalizarDialogo)
        {
            RestaurarTodasAnimacoesParaIdle();
        }

        dialogoAtivo = false;

        if (indicadorAvancar != null)
        {
            indicadorAvancar.SetActive(false);
        }

        if (canvasGroupCaixa != null)
        {
            canvasGroupCaixa.alpha = 0f;
            canvasGroupCaixa.gameObject.SetActive(false);
        }
    }

    private IEnumerator RotinaDialogo(IList<FalaDialogo> falas, Action<int, FalaDialogo> aoComecarFala)
    {
        dialogoAtivo = true;
        botaoEstavaPressionado = LerBotaoAvancarPressionado();
        AoIniciarDialogo?.Invoke();

        if (canvasGroupCaixa != null)
        {
            canvasGroupCaixa.gameObject.SetActive(true);
            yield return FadeCaixa(1f, duracaoFadeCaixa);
        }

        for (int i = 0; i < falas.Count; i++)
        {
            FalaDialogo fala = falas[i];
            if (fala == null) continue;

            if (fala.atrasoAntesDeMostrar > 0f)
            {
                yield return EsperarSegundos(fala.atrasoAntesDeMostrar);
            }

            AplicarIdentidadeFala(fala);
            AplicarAnimacoesDaFala(fala);
            aoComecarFala?.Invoke(i, fala);
            AoExibirFala?.Invoke(i, fala);

            if (indicadorAvancar != null)
            {
                indicadorAvancar.SetActive(false);
            }

            yield return DigitarEEsperarAvanco(fala.texto ?? string.Empty);

            if (audioSource != null && somAvancarFala != null)
            {
                audioSource.PlayOneShot(somAvancarFala);
            }
        }

        if (restaurarIdleAoFinalizarDialogo)
        {
            RestaurarTodasAnimacoesParaIdle();
        }

        if (indicadorAvancar != null)
        {
            indicadorAvancar.SetActive(false);
        }

        if (canvasGroupCaixa != null)
        {
            yield return FadeCaixa(0f, duracaoFadeCaixa);
            canvasGroupCaixa.gameObject.SetActive(false);
        }

        dialogoAtivo = false;
        rotinaDialogo = null;
        AoFinalizarDialogo?.Invoke();
    }

    private void AplicarAnimacoesDaFala(FalaDialogo fala)
    {
        Animator animRokuAtual = ObterAnimatorRoku();

        AtualizarAnimacaoPersonagem(
            animatorAang,
            "Aang",
            fala.estadoAnimacaoAang,
            estadoIdleAang,
            fala.manterAnimacaoAnteriorSeVazio,
            ref aangEmAnimacaoDeFala,
            ref hashRetornoAang);

        AtualizarAnimacaoPersonagem(
            animatorKatara,
            "Katara",
            fala.estadoAnimacaoKatara,
            estadoIdleKatara,
            fala.manterAnimacaoAnteriorSeVazio,
            ref kataraEmAnimacaoDeFala,
            ref hashRetornoKatara);

        AtualizarAnimacaoPersonagem(
            animRokuAtual,
            "Roku",
            fala.estadoAnimacaoRoku,
            estadoIdleRoku,
            fala.manterAnimacaoAnteriorSeVazio,
            ref rokuEmAnimacaoDeFala,
            ref hashRetornoRoku);
    }

    private void AtualizarAnimacaoPersonagem(
        Animator anim,
        string nomePersonagem,
        string nomeEstadoFala,
        string nomeEstadoIdle,
        bool manterAnteriorSeVazio,
        ref bool emAnimacaoDeFala,
        ref int hashRetornoSalvo)
    {
        bool temEstadoNovo = !string.IsNullOrWhiteSpace(nomeEstadoFala);

        if (anim == null)
        {
            if (temEstadoNovo)
            {
                Debug.LogWarning("[DialogoCutsceneController] Animator de " + nomePersonagem + " nao esta preenchido no Inspector.");
            }
            return;
        }

        if (!anim.isActiveAndEnabled)
        {
            if (temEstadoNovo)
            {
                Debug.LogWarning("[DialogoCutsceneController] Animator de " + nomePersonagem + " (" + anim.name + ") esta desativado no momento da fala.");
            }
            return;
        }

        if (temEstadoNovo)
        {
            string nomeLimpo = nomeEstadoFala.Trim();
            int hashAlvo = Animator.StringToHash(nomeLimpo);

            if (!anim.HasState(0, hashAlvo))
            {
                string nomeController = anim.runtimeAnimatorController != null ? anim.runtimeAnimatorController.name : "Sem Controller";
                Debug.LogWarning("[DialogoCutsceneController] Estado '" + nomeLimpo + "' nao encontrado na Base Layer de " + nomePersonagem + " (" + nomeController + ").");
                return;
            }

            if (!emAnimacaoDeFala)
            {
                hashRetornoSalvo = anim.GetCurrentAnimatorStateInfo(0).shortNameHash;
            }

            anim.CrossFadeInFixedTime(hashAlvo, duracaoCorteAnimacao, 0, 0f);
            emAnimacaoDeFala = true;
        }
        else if (emAnimacaoDeFala && !manterAnteriorSeVazio)
        {
            VoltarPersonagemParaIdle(anim, nomeEstadoIdle, hashRetornoSalvo);
            emAnimacaoDeFala = false;
        }
    }

    public void RestaurarTodasAnimacoesParaIdle()
    {
        if (aangEmAnimacaoDeFala)
        {
            VoltarPersonagemParaIdle(animatorAang, estadoIdleAang, hashRetornoAang);
            aangEmAnimacaoDeFala = false;
        }

        if (kataraEmAnimacaoDeFala)
        {
            VoltarPersonagemParaIdle(animatorKatara, estadoIdleKatara, hashRetornoKatara);
            kataraEmAnimacaoDeFala = false;
        }

        if (rokuEmAnimacaoDeFala)
        {
            VoltarPersonagemParaIdle(ObterAnimatorRoku(), estadoIdleRoku, hashRetornoRoku);
            rokuEmAnimacaoDeFala = false;
        }
    }

    private void VoltarPersonagemParaIdle(Animator anim, string nomeEstadoIdle, int hashFallback)
    {
        if (anim == null || !anim.isActiveAndEnabled) return;

        if (!string.IsNullOrWhiteSpace(nomeEstadoIdle))
        {
            int hashIdle = Animator.StringToHash(nomeEstadoIdle.Trim());
            if (anim.HasState(0, hashIdle))
            {
                anim.CrossFadeInFixedTime(hashIdle, duracaoCorteAnimacao, 0, 0f);
                return;
            }
        }

        if (hashFallback != 0 && anim.HasState(0, hashFallback))
        {
            anim.CrossFadeInFixedTime(hashFallback, duracaoCorteAnimacao, 0, 0f);
        }
    }

    private Animator ObterAnimatorRoku()
    {
        if (animatorRoku != null) return animatorRoku;

        if (RokuEspiritualController.Instance != null)
        {
            animatorRoku = RokuEspiritualController.Instance.GetComponentInChildren<Animator>();
        }

        return animatorRoku;
    }

    private void AplicarIdentidadeFala(FalaDialogo fala)
    {
        PerfilPersonagemDialogo perfil = ObterPerfil(fala.quemFala);

        string nomeFinal = !string.IsNullOrEmpty(fala.nomeCustomizado)
            ? fala.nomeCustomizado
            : (perfil != null && !string.IsNullOrEmpty(perfil.nomeExibicao) ? perfil.nomeExibicao : fala.quemFala.ToString());

        Color corFinal = perfil != null ? perfil.corNome : Color.white;
        Sprite retratoFinal = fala.retratoCustomizado != null
            ? fala.retratoCustomizado
            : (perfil != null ? perfil.retrato : null);

        if (textoNome != null)
        {
            textoNome.text = nomeFinal;
            textoNome.color = corFinal;
            textoNome.gameObject.SetActive(!string.IsNullOrEmpty(nomeFinal));
        }

        if (containerRetrato != null && imagemRetrato != null)
        {
            bool temRetrato = retratoFinal != null;
            containerRetrato.SetActive(temRetrato);
            if (temRetrato)
            {
                imagemRetrato.sprite = retratoFinal;
            }
        }
    }

    private IEnumerator DigitarEEsperarAvanco(string textoCompleto)
    {
        if (textoFala == null)
        {
            yield break;
        }

        textoFala.text = textoCompleto;
        textoFala.ForceMeshUpdate();

        int totalCaracteres = textoFala.textInfo.characterCount;
        textoFala.maxVisibleCharacters = 0;

        float tempoDecorridoFala = 0f;
        float caracteresVisiveis = 0f;
        bool digitacaoConcluida = totalCaracteres == 0 || caracteresPorSegundo <= 0f;

        if (digitacaoConcluida)
        {
            textoFala.maxVisibleCharacters = totalCaracteres;
        }

        while (!digitacaoConcluida)
        {
            float dt = ObterDeltaTime();
            tempoDecorridoFala += dt;

            if (tempoDecorridoFala >= delayMinimoPorFala && ApertouAvancarNesteFrame())
            {
                textoFala.maxVisibleCharacters = totalCaracteres;
                digitacaoConcluida = true;
                break;
            }

            caracteresVisiveis += caracteresPorSegundo * dt;
            int quantidade = Mathf.Min(totalCaracteres, Mathf.FloorToInt(caracteresVisiveis));
            textoFala.maxVisibleCharacters = quantidade;

            if (quantidade >= totalCaracteres)
            {
                digitacaoConcluida = true;
            }

            yield return null;
        }

        if (indicadorAvancar != null)
        {
            indicadorAvancar.SetActive(true);
        }

        while (true)
        {
            tempoDecorridoFala += ObterDeltaTime();

            if (tempoDecorridoFala >= delayMinimoPorFala && ApertouAvancarNesteFrame())
            {
                break;
            }

            yield return null;
        }
    }

    private bool ApertouAvancarNesteFrame()
    {
        bool pressionadoAgora = LerBotaoAvancarPressionado();
        bool apertou = pressionadoAgora && !botaoEstavaPressionado;
        botaoEstavaPressionado = pressionadoAgora;
        return apertou;
    }

    private bool LerBotaoAvancarPressionado()
    {
        if (controleAvancar != null && controleAvancar.action != null)
        {
            if (!controleAvancar.action.enabled)
            {
                controleAvancar.action.Enable();
            }

            if (controleAvancar.action.IsPressed())
            {
                return true;
            }
        }

        if (usarTeclasEControleBackup)
        {
            if (Keyboard.current != null &&
                (Keyboard.current.spaceKey.isPressed ||
                 Keyboard.current.enterKey.isPressed ||
                 Keyboard.current.eKey.isPressed))
            {
                return true;
            }

            if (Gamepad.current != null && Gamepad.current.buttonSouth.isPressed)
            {
                return true;
            }

            if (Mouse.current != null && Mouse.current.leftButton.isPressed)
            {
                return true;
            }
        }

        return false;
    }

    private PerfilPersonagemDialogo ObterPerfil(PersonagemDialogo personagem)
    {
        for (int i = 0; i < perfisPersonagens.Count; i++)
        {
            if (perfisPersonagens[i] != null && perfisPersonagens[i].personagem == personagem)
            {
                return perfisPersonagens[i];
            }
        }

        return null;
    }

    private IEnumerator FadeCaixa(float alphaAlvo, float duracao)
    {
        if (canvasGroupCaixa == null) yield break;

        float alphaInicial = canvasGroupCaixa.alpha;
        if (duracao <= 0f)
        {
            canvasGroupCaixa.alpha = alphaAlvo;
            yield break;
        }

        float tempo = 0f;
        while (tempo < duracao)
        {
            tempo += ObterDeltaTime();
            float t = Mathf.Clamp01(tempo / duracao);
            canvasGroupCaixa.alpha = Mathf.Lerp(alphaInicial, alphaAlvo, Mathf.SmoothStep(0f, 1f, t));
            yield return null;
        }

        canvasGroupCaixa.alpha = alphaAlvo;
    }

    private IEnumerator EsperarSegundos(float segundos)
    {
        float tempo = 0f;
        while (tempo < segundos)
        {
            tempo += ObterDeltaTime();
            yield return null;
        }
    }

    private float ObterDeltaTime()
    {
        return usarTempoNaoEscalado ? Time.unscaledDeltaTime : Time.deltaTime;
    }

    [ContextMenu("Testar Dialogo")]
    private void ContextTestarDialogo()
    {
        if (!Application.isPlaying) return;
        ReproduzirDialogo(falasDeTeste);
    }
}