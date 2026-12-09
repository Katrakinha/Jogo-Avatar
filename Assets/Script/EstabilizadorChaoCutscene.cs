using System;
using UnityEngine;
using UnityEngine.AI;

public class EstabilizadorChaoCutscene : MonoBehaviour
{
    [Header("Assentamento no Chao")]
    [SerializeField] private bool assentarNoChaoAoIniciar = true;
    [SerializeField] private float alturaInicioRaycast = 1.5f;
    [SerializeField] private float distanciaRaycast = 5.0f;
    [SerializeField] private float deslocamentoPe = 0.02f;
    [SerializeField] private LayerMask mascaraDeteccaoChao = ~0;
    [SerializeField] private bool incluirLayerDoChaoNoGroundLayer = true;

    [Header("Estabilizacao Durante a Cutscene")]
    [SerializeField] private bool zerarFisicaDuranteCutscene = true;
    [SerializeField] private bool forcarAnimacaoChaoNaCutscene = true;
    [SerializeField] private string parametroGrounded = "isGrounded";
    [SerializeField] private string parametroVelocidade = "Speed";
    [SerializeField] private string parametroVelocidadeY = "yVelocity";
    [SerializeField] private string nomeEstadoIdleOpcional = "";

    [Header("Referencias Opcionais")]
    [SerializeField] private Rigidbody rb;
    [SerializeField] private NavMeshAgent navAgent;
    [SerializeField] private Animator animator;
    [SerializeField] private PlayerMovement scriptMovimento;

    [Header("Gizmos")]
    [SerializeField] private bool mostrarGizmos = true;

    private bool estavaEmCutscene;
    private bool forcouEstadoIdleNestaCutscene;
    private bool temParamGrounded;
    private bool temParamVelocidade;
    private bool temParamVelocidadeY;
    private int hashGrounded;
    private int hashVelocidade;
    private int hashVelocidadeY;

    private void Awake()
    {
        if (rb == null) rb = GetComponent<Rigidbody>();
        if (navAgent == null) navAgent = GetComponent<NavMeshAgent>();
        if (animator == null) animator = GetComponentInChildren<Animator>();
        if (scriptMovimento == null) scriptMovimento = GetComponent<PlayerMovement>();

        CachearParametrosAnimator();
    }

    private void Start()
    {
        if (assentarNoChaoAoIniciar)
        {
            AssentarNoChao(true);
        }

        if (GameplayLockManager.Instance != null && GameplayLockManager.Instance.EmCutscene)
        {
            estavaEmCutscene = true;
            AplicarEstadoCutscene();
        }
    }

    private void LateUpdate()
    {
        bool emCutsceneAgora = GameplayLockManager.Instance != null && GameplayLockManager.Instance.EmCutscene;

        if (emCutsceneAgora)
        {
            AplicarEstadoCutscene();
            estavaEmCutscene = true;
            return;
        }

        if (estavaEmCutscene)
        {
            estavaEmCutscene = false;
            forcouEstadoIdleNestaCutscene = false;
            FinalizarEstabilizacaoCutscene();
        }
    }

    public void AssentarNoChao(bool verificarGroundLayer)
    {
        Vector3 origem = transform.position + Vector3.up * alturaInicioRaycast;
        RaycastHit[] hits = Physics.RaycastAll(origem, Vector3.down, distanciaRaycast, mascaraDeteccaoChao, QueryTriggerInteraction.Ignore);

        if (hits == null || hits.Length == 0) return;

        bool encontrouChao = false;
        RaycastHit melhorHit = default;
        float menorDistancia = float.MaxValue;

        for (int i = 0; i < hits.Length; i++)
        {
            Collider col = hits[i].collider;
            if (col == null) continue;
            if (col.transform == transform || col.transform.IsChildOf(transform)) continue;

            if (hits[i].distance < menorDistancia)
            {
                menorDistancia = hits[i].distance;
                melhorHit = hits[i];
                encontrouChao = true;
            }
        }

        if (!encontrouChao) return;

        if (verificarGroundLayer)
        {
            VerificarLayerChao(melhorHit.collider.gameObject);
        }

        Vector3 novaPosicao = new Vector3(transform.position.x, melhorHit.point.y + deslocamentoPe, transform.position.z);

        if (navAgent != null && navAgent.enabled)
        {
            navAgent.Warp(novaPosicao);
        }
        else
        {
            transform.position = novaPosicao;
            if (rb != null && !rb.isKinematic)
            {
                rb.position = novaPosicao;
                rb.linearVelocity = Vector3.zero;
                rb.angularVelocity = Vector3.zero;
            }
        }
    }

    private void VerificarLayerChao(GameObject objetoChao)
    {
        if (scriptMovimento == null || objetoChao == null) return;

        int layerChao = objetoChao.layer;
        int mascaraLayer = 1 << layerChao;

        if ((scriptMovimento.groundLayer.value & mascaraLayer) == 0)
        {
            string nomeLayer = LayerMask.LayerToName(layerChao);

            if (incluirLayerDoChaoNoGroundLayer)
            {
                scriptMovimento.groundLayer = scriptMovimento.groundLayer | mascaraLayer;
                Debug.LogWarning("[EstabilizadorChaoCutscene] O chao '" + objetoChao.name + "' estava na Layer '" + nomeLayer + "' fora do Ground Layer de " + name + ". Layer adicionada automaticamente em runtime.");
            }
            else
            {
                Debug.LogWarning("[EstabilizadorChaoCutscene] O chao '" + objetoChao.name + "' esta na Layer '" + nomeLayer + "', que nao esta marcada no Ground Layer de " + name + ".");
            }
        }
    }

    private void AplicarEstadoCutscene()
    {
        if (zerarFisicaDuranteCutscene && rb != null && !rb.isKinematic)
        {
            rb.linearVelocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
        }

        if (!forcarAnimacaoChaoNaCutscene || animator == null) return;

        if (temParamGrounded)
        {
            animator.SetBool(hashGrounded, true);
        }

        if (temParamVelocidade)
        {
            animator.SetFloat(hashVelocidade, 0f);
        }

        if (temParamVelocidadeY)
        {
            animator.SetFloat(hashVelocidadeY, 0f);
        }

        if (!forcouEstadoIdleNestaCutscene && !string.IsNullOrEmpty(nomeEstadoIdleOpcional))
        {
            animator.CrossFadeInFixedTime(nomeEstadoIdleOpcional, 0.1f, 0);
            forcouEstadoIdleNestaCutscene = true;
        }
    }

    private void FinalizarEstabilizacaoCutscene()
    {
        AssentarNoChao(false);

        if (rb != null && !rb.isKinematic)
        {
            rb.linearVelocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
            rb.WakeUp();
        }
    }

    private void CachearParametrosAnimator()
    {
        if (animator == null) return;

        AnimatorControllerParameter[] parametros = animator.parameters;
        for (int i = 0; i < parametros.Length; i++)
        {
            AnimatorControllerParameter p = parametros[i];

            if (!temParamGrounded && p.type == AnimatorControllerParameterType.Bool &&
                CorrespondeParametro(p.name, parametroGrounded, "isGrounded", "Grounded", "NoChao"))
            {
                temParamGrounded = true;
                hashGrounded = p.nameHash;
            }
            else if (!temParamVelocidade && p.type == AnimatorControllerParameterType.Float &&
                CorrespondeParametro(p.name, parametroVelocidade, "Speed", "Velocidade", "MoveSpeed"))
            {
                temParamVelocidade = true;
                hashVelocidade = p.nameHash;
            }
            else if (!temParamVelocidadeY && p.type == AnimatorControllerParameterType.Float &&
                CorrespondeParametro(p.name, parametroVelocidadeY, "yVelocity", "VerticalSpeed", "VelocidadeY"))
            {
                temParamVelocidadeY = true;
                hashVelocidadeY = p.nameHash;
            }
        }
    }

    private bool CorrespondeParametro(string nomeAtual, string configurado, params string[] apelidos)
    {
        if (!string.IsNullOrEmpty(configurado) && string.Equals(nomeAtual, configurado, StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        for (int i = 0; i < apelidos.Length; i++)
        {
            if (string.Equals(nomeAtual, apelidos[i], StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }

        return false;
    }

    private void OnDrawGizmosSelected()
    {
        if (!mostrarGizmos) return;

        Vector3 origem = transform.position + Vector3.up * alturaInicioRaycast;
        Vector3 fim = origem + Vector3.down * distanciaRaycast;

        Gizmos.color = Color.cyan;
        Gizmos.DrawWireSphere(origem, 0.08f);
        Gizmos.DrawLine(origem, fim);

        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position + Vector3.up * deslocamentoPe, 0.1f);
    }
}