using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Events;

public class PortaoManivela : MonoBehaviour
{
    [Header("Controles")]
    public InputActionReference controleInteracao;

    [Header("Restricao de Personagem")]
    [SerializeField] private bool restringirPersonagem = true;
    [SerializeField] private PersonagemID personagemPermitido = PersonagemID.Aang;
    [SerializeField] private UnityEvent aoTentarComPersonagemInvalido;

    [Header("Area de Interacao")]
    public float raioDeInteracao = 4.5f;
    public Vector3 offsetCentroInteracao = Vector3.zero;

    [Header("Trava de Construcao (Opcional)")]
    public LegoBuilder legoBuilderDaManivela;

    [Header("Animacao do Jogador (Dobra de Ar)")]
    public Animator animadorJogador;
    public string parametroGirando = "isBendingCrank";

    [Header("Efeitos Visuais (VFX)")]
    public GameObject efeitoTornadoVFX;

    [Header("Mecanica da Manivela")]
    public float tempoParaAbrirTotal = 3f;
    public Vector3 eixoDeGiro = new Vector3(0, 1, 0);

    [Header("Referencias do Portao")]
    public Transform barrasBaixo;
    public Transform pivotBarrasCima;
    public Collider colisorPortao;

    [Header("Configuracoes da FASE 1 (Subida)")]
    public Vector3 eixoDeSubida = new Vector3(0, 1, 0);
    public float distanciaSubida = 2f;

    [Header("Configuracoes da FASE 2 (Esmagamento)")]
    public Vector3 eixoDeEsmagamento = new Vector3(0, 1, 0);
    public float escalaFinalCima = 0.1f;

    [Header("Restauracao por Save (Portao Aberto + Caixa + Manivela)")]
    [SerializeField] private MontadorPecasCeuCutscene montadorCaixaGarraOpcional;
    [SerializeField] private GameObject[] objetosParaDesativarAoRestaurarAberto;
    [SerializeField] private GameObject[] objetosParaAtivarAoRestaurarAberto;
    [SerializeField, Min(0f)] private float tempoReforcoAposSave = 2.5f;
    [SerializeField] private UnityEvent aoRestaurarPortaoAbertoPorSave;

    [Header("Eventos")]
    public UnityEvent aoAbrirPortao;

    private Vector3 posInicialBaixo;
    private Vector3 escalaInicialCima;
    private bool referenciasIniciaisCapturadas = false;

    private bool portaoAberto = false;
    private bool fase1Concluida = false;
    private float progressoGiro = 0f;
    private bool interagindoAgora = false;
    private float timerReforcoSaveAberto = 0f;

    private IdentidadePersonagem[] personagensDaCena;
    private IdentidadePersonagem jogadorAtualId;
    private Transform jogadorTransform;
    private PlayerMovement jogadorMovimento;
    private Rigidbody jogadorRb;
    private Animator animadorAtivo;

    void Awake()
    {
        CapturarReferenciasIniciais();
    }

    void OnEnable()
    {
        if (controleInteracao != null) controleInteracao.action.Enable();
    }

    void OnDisable()
    {
        if (interagindoAgora) PararInteracao();
        if (controleInteracao != null) controleInteracao.action.Disable();
    }

    void Start()
    {
        CapturarReferenciasIniciais();
        if (efeitoTornadoVFX != null) efeitoTornadoVFX.SetActive(false);

        personagensDaCena = FindObjectsByType<IdentidadePersonagem>(FindObjectsSortMode.None);
    }

    void Update()
    {
        if (portaoAberto) return;

        if (legoBuilderDaManivela != null && !legoBuilderDaManivela.estaConstruido)
        {
            if (interagindoAgora) PararInteracao();
            return;
        }

        if (controleInteracao == null) return;

        bool botaoSegurado = controleInteracao.action.IsPressed();

        if (interagindoAgora)
        {
            bool liderAindaValido = jogadorAtualId != null &&
                                    jogadorAtualId.isPlayerControlled &&
                                    PersonagemPodeInteragir(jogadorAtualId);

            if (!botaoSegurado || !liderAindaValido)
            {
                PararInteracao();
                return;
            }

            if (jogadorRb != null)
            {
                jogadorRb.linearVelocity = new Vector3(0f, jogadorRb.linearVelocity.y, 0f);
            }

            if (jogadorTransform != null)
            {
                Vector3 centro = transform.position + offsetCentroInteracao;
                Vector3 direcaoAlvo = centro - jogadorTransform.position;
                direcaoAlvo.y = 0f;

                if (direcaoAlvo.sqrMagnitude > 0.001f)
                {
                    Quaternion rotacaoAlvo = Quaternion.LookRotation(direcaoAlvo);
                    jogadorTransform.rotation = Quaternion.Slerp(jogadorTransform.rotation, rotacaoAlvo, 10f * Time.deltaTime);
                }
            }

            AbrirPortao();
            return;
        }

        if (botaoSegurado)
        {
            IdentidadePersonagem liderPerto = ObterLiderNaArea();
            if (liderPerto != null)
            {
                if (PersonagemPodeInteragir(liderPerto))
                {
                    IniciarInteracao(liderPerto);
                }
                else if (controleInteracao.action.WasPressedThisFrame())
                {
                    aoTentarComPersonagemInvalido?.Invoke();
                }
            }
        }
    }

    void LateUpdate()
    {
        if (timerReforcoSaveAberto <= 0f || !portaoAberto) return;

        timerReforcoSaveAberto -= Time.unscaledDeltaTime;
        AplicarEstadoVisualAberto();
    }

    public void RestaurarPortaoAbertoImediato()
    {
        CapturarReferenciasIniciais();

        if (interagindoAgora) PararInteracao();

        portaoAberto = true;
        fase1Concluida = true;
        progressoGiro = 1f;
        timerReforcoSaveAberto = tempoReforcoAposSave;

        if (montadorCaixaGarraOpcional != null)
        {
            montadorCaixaGarraOpcional.StopAllCoroutines();
        }

        if (legoBuilderDaManivela != null)
        {
            legoBuilderDaManivela.estaConstruido = true;
        }

        AplicarEstadoVisualAberto();
        aoRestaurarPortaoAbertoPorSave?.Invoke();
    }

    private void CapturarReferenciasIniciais()
    {
        if (referenciasIniciaisCapturadas) return;
        referenciasIniciaisCapturadas = true;

        if (legoBuilderDaManivela == null) legoBuilderDaManivela = GetComponentInParent<LegoBuilder>();
        if (barrasBaixo != null) posInicialBaixo = barrasBaixo.localPosition;
        if (pivotBarrasCima != null) escalaInicialCima = pivotBarrasCima.localScale;
    }

    private void AplicarEstadoVisualAberto()
    {
        if (efeitoTornadoVFX != null && efeitoTornadoVFX.activeSelf)
        {
            efeitoTornadoVFX.SetActive(false);
        }

        transform.localRotation = Quaternion.Euler(eixoDeGiro * 360f);

        if (barrasBaixo != null && barrasBaixo.gameObject.activeSelf)
        {
            barrasBaixo.gameObject.SetActive(false);
        }

        if (pivotBarrasCima != null)
        {
            pivotBarrasCima.localScale = CalcularEscalaFinalCima();
        }

        if (colisorPortao != null && colisorPortao.enabled)
        {
            colisorPortao.enabled = false;
        }

        if (objetosParaDesativarAoRestaurarAberto != null)
        {
            for (int i = 0; i < objetosParaDesativarAoRestaurarAberto.Length; i++)
            {
                GameObject obj = objetosParaDesativarAoRestaurarAberto[i];
                if (obj != null && obj.activeSelf)
                {
                    obj.SetActive(false);
                }
            }
        }

        if (objetosParaAtivarAoRestaurarAberto != null)
        {
            for (int i = 0; i < objetosParaAtivarAoRestaurarAberto.Length; i++)
            {
                GameObject obj = objetosParaAtivarAoRestaurarAberto[i];
                if (obj != null && !obj.activeSelf)
                {
                    obj.SetActive(true);
                }
            }
        }
    }

    private Vector3 CalcularEscalaFinalCima()
    {
        return new Vector3(
            escalaInicialCima.x * (eixoDeEsmagamento.x != 0 ? escalaFinalCima : 1f),
            escalaInicialCima.y * (eixoDeEsmagamento.y != 0 ? escalaFinalCima : 1f),
            escalaInicialCima.z * (eixoDeEsmagamento.z != 0 ? escalaFinalCima : 1f)
        );
    }

    private bool PersonagemPodeInteragir(IdentidadePersonagem personagem)
    {
        if (personagem == null) return false;
        if (!restringirPersonagem) return true;

        return personagem.idDoPersonagem == personagemPermitido;
    }

    private IdentidadePersonagem ObterLiderNaArea()
    {
        if (personagensDaCena == null || personagensDaCena.Length == 0)
        {
            personagensDaCena = FindObjectsByType<IdentidadePersonagem>(FindObjectsSortMode.None);
        }

        Vector3 centro = transform.position + offsetCentroInteracao;
        Vector2 centroPlano = new Vector2(centro.x, centro.z);

        for (int i = 0; i < personagensDaCena.Length; i++)
        {
            IdentidadePersonagem p = personagensDaCena[i];
            if (p == null || !p.isPlayerControlled) continue;

            Vector2 posPlayerPlano = new Vector2(p.transform.position.x, p.transform.position.z);
            if (Vector2.Distance(posPlayerPlano, centroPlano) <= raioDeInteracao)
            {
                return p;
            }
        }

        return null;
    }

    private void IniciarInteracao(IdentidadePersonagem lider)
    {
        interagindoAgora = true;
        jogadorAtualId = lider;
        jogadorTransform = lider.transform;
        jogadorMovimento = lider.GetComponent<PlayerMovement>();
        jogadorRb = lider.GetComponent<Rigidbody>();

        animadorAtivo = lider.GetComponentInChildren<Animator>();
        if (animadorAtivo == null) animadorAtivo = animadorJogador;

        if (animadorAtivo != null) animadorAtivo.SetBool(parametroGirando, true);
        if (efeitoTornadoVFX != null) efeitoTornadoVFX.SetActive(true);
        if (jogadorMovimento != null)
        {
            jogadorMovimento.currentSpeed = 0f;
            jogadorMovimento.enabled = false;
        }
        if (jogadorRb != null)
        {
            jogadorRb.linearVelocity = new Vector3(0f, jogadorRb.linearVelocity.y, 0f);
        }
    }

    private void PararInteracao()
    {
        interagindoAgora = false;

        if (animadorAtivo != null) animadorAtivo.SetBool(parametroGirando, false);
        if (animadorJogador != null) animadorJogador.SetBool(parametroGirando, false);
        if (efeitoTornadoVFX != null) efeitoTornadoVFX.SetActive(false);
        if (jogadorMovimento != null) jogadorMovimento.enabled = true;

        jogadorAtualId = null;
        jogadorTransform = null;
        jogadorMovimento = null;
        jogadorRb = null;
        animadorAtivo = null;
    }

    private void AbrirPortao()
    {
        progressoGiro += Time.deltaTime / Mathf.Max(0.1f, tempoParaAbrirTotal);
        progressoGiro = Mathf.Clamp01(progressoGiro);

        transform.localRotation = Quaternion.Euler(eixoDeGiro * (progressoGiro * 360f));

        if (progressoGiro <= 0.5f)
        {
            float tempoSubida = progressoGiro / 0.5f;
            if (barrasBaixo != null)
            {
                barrasBaixo.localPosition = posInicialBaixo + (eixoDeSubida * (distanciaSubida * tempoSubida));
            }
        }
        else
        {
            if (!fase1Concluida && barrasBaixo != null)
            {
                barrasBaixo.gameObject.SetActive(false);
                fase1Concluida = true;
            }

            float tempoEsmagamento = (progressoGiro - 0.5f) / 0.5f;

            if (pivotBarrasCima != null)
            {
                pivotBarrasCima.localScale = Vector3.Lerp(escalaInicialCima, CalcularEscalaFinalCima(), tempoEsmagamento);
            }
        }

        if (progressoGiro >= 1f)
        {
            portaoAberto = true;
            PararInteracao();

            if (colisorPortao != null)
            {
                colisorPortao.enabled = false;
            }

            aoAbrirPortao?.Invoke();
        }
    }

    void OnDrawGizmosSelected()
    {
        Vector3 centro = transform.position + offsetCentroInteracao;
        Gizmos.color = new Color(0.2f, 1f, 0.4f, 0.2f);
        Gizmos.DrawSphere(centro, raioDeInteracao);
        Gizmos.color = Color.green;
        Gizmos.DrawWireSphere(centro, raioDeInteracao);
    }
}