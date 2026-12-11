using System.Collections;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;

public class MenuPrincipalController : MonoBehaviour
{
    [Header("Cena de Destino (Editavel)")]
    [SerializeField] private string nomeCenaJogo = "Tutorial";

    [Header("Referencias da UI")]
    [SerializeField] private CanvasGroup grupoUIPrincipal;
    [SerializeField] private CanvasGroup telaFadePreto;
    [SerializeField] private GameObject primeiroBotaoSelecionado;

    [Header("Tempos de Fade")]
    [SerializeField] private bool fazerFadeEntradaAoAbrir = true;
    [SerializeField, Min(0f)] private float duracaoFadeEntrada = 0.8f;
    [SerializeField, Min(0f)] private float duracaoFadeSaidaUI = 0.45f;
    [SerializeField, Min(0f)] private float duracaoFadePretoTrocaCena = 0.75f;

    [Header("Navegacao Controle e Teclado")]
    [SerializeField] private bool manterSempreUmBotaoSelecionado = true;

    [Header("Integracao Passo 3 (Voo do Aang)")]
    [SerializeField] private bool usarSequenciaExternaAoJogar = false;
    [SerializeField] private UnityEvent aoIniciarSequenciaJogar;

    private GameObject ultimoBotaoSelecionado;
    private bool transicionando;

    public bool EstaTransicionando => transicionando;

    private void Start()
    {
        Time.timeScale = 1f;
        Cursor.visible = true;
        Cursor.lockState = CursorLockMode.None;

        ultimoBotaoSelecionado = primeiroBotaoSelecionado;

        if (grupoUIPrincipal != null)
        {
            grupoUIPrincipal.alpha = 1f;
            grupoUIPrincipal.interactable = true;
            grupoUIPrincipal.blocksRaycasts = true;
        }

        if (telaFadePreto != null)
        {
            telaFadePreto.interactable = false;
            telaFadePreto.blocksRaycasts = false;
            telaFadePreto.alpha = fazerFadeEntradaAoAbrir ? 1f : 0f;
        }

        StartCoroutine(RotinaInicializacao());
    }

    private void Update()
    {
        if (transicionando || !manterSempreUmBotaoSelecionado) return;
        if (EventSystem.current == null) return;

        GameObject selecionadoAtual = EventSystem.current.currentSelectedGameObject;

        if (selecionadoAtual != null && selecionadoAtual.activeInHierarchy)
        {
            ultimoBotaoSelecionado = selecionadoAtual;
        }
        else
        {
            GameObject alvo = ultimoBotaoSelecionado != null && ultimoBotaoSelecionado.activeInHierarchy
                ? ultimoBotaoSelecionado
                : primeiroBotaoSelecionado;

            if (alvo != null && alvo.activeInHierarchy)
            {
                EventSystem.current.SetSelectedGameObject(alvo);
            }
        }
    }

    public void ClicarJogar()
    {
        if (transicionando) return;

        transicionando = true;
        TravarInteracaoUI();
        StartCoroutine(RotinaIniciarJogo());
    }

    public void ClicarSair()
    {
        if (transicionando) return;

        transicionando = true;
        TravarInteracaoUI();
        StartCoroutine(RotinaSairJogo());
    }

    public void ConcluirTransicaoECarregarCena()
    {
        StartCoroutine(RotinaFadePretoECarregar());
    }

    public Coroutine EsconderUIEmFade()
    {
        return StartCoroutine(RotinaFadeCanvasGroup(grupoUIPrincipal, 0f, duracaoFadeSaidaUI));
    }

    private IEnumerator RotinaInicializacao()
    {
        SelecionarPrimeiroBotao();

        if (fazerFadeEntradaAoAbrir && telaFadePreto != null)
        {
            yield return StartCoroutine(RotinaFadeCanvasGroup(telaFadePreto, 0f, duracaoFadeEntrada));
        }
    }

    private IEnumerator RotinaIniciarJogo()
    {
        yield return StartCoroutine(RotinaFadeCanvasGroup(grupoUIPrincipal, 0f, duracaoFadeSaidaUI));

        if (usarSequenciaExternaAoJogar)
        {
            aoIniciarSequenciaJogar?.Invoke();
            yield break;
        }

        yield return StartCoroutine(RotinaFadePretoECarregar());
    }

    private IEnumerator RotinaFadePretoECarregar()
    {
        if (telaFadePreto != null)
        {
            telaFadePreto.blocksRaycasts = true;
            yield return StartCoroutine(RotinaFadeCanvasGroup(telaFadePreto, 1f, duracaoFadePretoTrocaCena));
        }

        if (!string.IsNullOrWhiteSpace(nomeCenaJogo))
        {
            SceneManager.LoadScene(nomeCenaJogo);
        }
    }

    private IEnumerator RotinaSairJogo()
    {
        if (telaFadePreto != null)
        {
            telaFadePreto.blocksRaycasts = true;
            yield return StartCoroutine(RotinaFadeCanvasGroup(telaFadePreto, 1f, 0.45f));
        }

#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    private void TravarInteracaoUI()
    {
        if (grupoUIPrincipal != null)
        {
            grupoUIPrincipal.interactable = false;
            grupoUIPrincipal.blocksRaycasts = false;
        }

        if (EventSystem.current != null)
        {
            EventSystem.current.SetSelectedGameObject(null);
        }
    }

    private void SelecionarPrimeiroBotao()
    {
        if (EventSystem.current != null && primeiroBotaoSelecionado != null)
        {
            EventSystem.current.SetSelectedGameObject(null);
            EventSystem.current.SetSelectedGameObject(primeiroBotaoSelecionado);
        }
    }

    private IEnumerator RotinaFadeCanvasGroup(CanvasGroup grupo, float alphaAlvo, float duracao)
    {
        if (grupo == null) yield break;

        if (duracao <= 0f)
        {
            grupo.alpha = alphaAlvo;
            yield break;
        }

        float alphaInicial = grupo.alpha;
        float tempo = 0f;

        while (tempo < duracao)
        {
            tempo += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(tempo / duracao);
            grupo.alpha = Mathf.Lerp(alphaInicial, alphaAlvo, Mathf.SmoothStep(0f, 1f, t));
            yield return null;
        }

        grupo.alpha = alphaAlvo;
    }
}