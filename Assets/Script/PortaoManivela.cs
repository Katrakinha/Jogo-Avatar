using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Events;

public class PortaoManivela : MonoBehaviour
{
    [Header("Controles")]
    public InputActionReference controleInteracao;

    [Header("Área de Interação")]
    public float raioDeInteracao = 4.5f;
    public Vector3 offsetCentroInteracao = Vector3.zero;

    [Header("Trava de Construção (Opcional)")]
    public LegoBuilder legoBuilderDaManivela;

    [Header("Animação do Jogador (Dobra de Ar)")]
    public Animator animadorJogador;
    public string parametroGirando = "isBendingCrank";

    [Header("Efeitos Visuais (VFX)")]
    public GameObject efeitoTornadoVFX;

    [Header("Mecânica da Manivela")]
    public float tempoParaAbrirTotal = 3f;
    public Vector3 eixoDeGiro = new Vector3(0, 1, 0);

    [Header("Referências do Portão")]
    public Transform barrasBaixo;
    public Transform pivotBarrasCima;
    public Collider colisorPortao;

    [Header("Configurações da FASE 1 (Subida)")]
    public Vector3 eixoDeSubida = new Vector3(0, 1, 0);
    public float distanciaSubida = 2f;

    [Header("Configurações da FASE 2 (Esmagamento)")]
    public Vector3 eixoDeEsmagamento = new Vector3(0, 1, 0);
    public float escalaFinalCima = 0.1f;

    [Header("Eventos")]
    public UnityEvent aoAbrirPortao;

    private Vector3 posInicialBaixo;
    private Vector3 escalaInicialCima;

    private bool portaoAberto = false;
    private bool fase1Concluida = false;
    private float progressoGiro = 0f;
    private bool interagindoAgora = false;

    private IdentidadePersonagem[] personagensDaCena;
    private IdentidadePersonagem jogadorAtualId;
    private Transform jogadorTransform;
    private PlayerMovement jogadorMovimento;
    private Rigidbody jogadorRb;
    private Animator animadorAtivo;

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
        if (legoBuilderDaManivela == null) legoBuilderDaManivela = GetComponentInParent<LegoBuilder>();
        if (barrasBaixo != null) posInicialBaixo = barrasBaixo.localPosition;
        if (pivotBarrasCima != null) escalaInicialCima = pivotBarrasCima.localScale;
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
            bool liderAindaAtivo = jogadorAtualId == null || jogadorAtualId.isPlayerControlled;

            if (!botaoSegurado || !liderAindaAtivo)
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
                IniciarInteracao(liderPerto);
            }
        }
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
                Vector3 escalaAlvo = new Vector3(
                    escalaInicialCima.x * (eixoDeEsmagamento.x != 0 ? escalaFinalCima : 1f),
                    escalaInicialCima.y * (eixoDeEsmagamento.y != 0 ? escalaFinalCima : 1f),
                    escalaInicialCima.z * (eixoDeEsmagamento.z != 0 ? escalaFinalCima : 1f)
                );

                pivotBarrasCima.localScale = Vector3.Lerp(escalaInicialCima, escalaAlvo, tempoEsmagamento);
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
        Gizmos.color = Color.green;
        Gizmos.DrawWireSphere(transform.position + offsetCentroInteracao, raioDeInteracao);
    }
}