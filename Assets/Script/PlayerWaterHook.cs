using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerWaterHook : MonoBehaviour
{
    [Header("Inputs")]
    public InputActionReference controleMirar;
    public InputActionReference controleAcao;

    [Header("Referências do Jogador")]
    public IdentidadePersonagem identidade;
    public Animator anim;
    public PlayerMovement scriptMovimento;
    public PlayerCombat scriptCombate;
    public Transform maoChicote;

    [Header("Restrição de Dobra")]
    [SerializeField] private bool exigirEstadoAvatarSeForAang = true;

    [Header("UI da Mira")]
    public GameObject uiMiraGancho;

    [Header("Configurações do Chicote (Objeto 3D)")]
    public Transform chicote3D;
    public float alcanceMaximoGancho = 80f;
    public float grossuraChicoteXZ = 0.35f;
    public bool dividirEscalaYPorDois = true;

    public bool EstaSegurandoMira => isAiming;
    public bool EstaUsandoGancho => isHooked && alvoAtual != null;
    public bool EstaMirandoEmGancho => isAiming && alvoDetectadoNaMira != null;

    private bool isAiming = false;
    private bool isHooked = false;
    private GanchoModular alvoAtual;
    private GanchoModular alvoDetectadoNaMira;
    private Rigidbody rb;

    void Awake()
    {
        rb = GetComponent<Rigidbody>();
        if (identidade == null) identidade = GetComponent<IdentidadePersonagem>();
        if (scriptMovimento == null) scriptMovimento = GetComponent<PlayerMovement>();
        if (scriptCombate == null) scriptCombate = GetComponent<PlayerCombat>();
        if (anim == null) anim = GetComponentInChildren<Animator>();
    }

    void Start()
    {
        if (uiMiraGancho != null) uiMiraGancho.SetActive(false);

        if (chicote3D != null)
        {
            if (chicote3D.localScale.x > 0.01f) grossuraChicoteXZ = chicote3D.localScale.x;
            chicote3D.gameObject.SetActive(false);
        }
    }

    void OnEnable()
    {
        if (controleMirar != null) controleMirar.action.Enable();
        if (controleAcao != null) controleAcao.action.Enable();
    }

    void OnDisable()
    {
        if (controleMirar != null) controleMirar.action.Disable();
        if (controleAcao != null) controleAcao.action.Disable();
        CancelarGanchoForcado();
    }

    private bool PodeUsarChicoteDeAgua()
    {
        if (!GameplayLockManager.EstaLiberado(MecanicaJogo.InteracaoConstrucao))
        {
            return false;
        }

        if (exigirEstadoAvatarSeForAang && identidade != null && identidade.idDoPersonagem == PersonagemID.Aang && !identidade.emEstadoAvatar)
        {
            return false;
        }

        return true;
    }

    void Update()
    {
        if (identidade != null && !identidade.isPlayerControlled)
        {
            if (isHooked || isAiming)
            {
                CancelarGanchoForcado();
            }
            return;
        }

        if (!PodeUsarChicoteDeAgua())
        {
            if (isHooked || isAiming)
            {
                CancelarGanchoForcado();
            }
            return;
        }

        if (controleMirar == null || controleAcao == null) return;

        isAiming = controleMirar.action.IsPressed();

        if (isHooked)
        {
            if (alvoAtual == null)
            {
                FalharMinigame();
                return;
            }

            if (rb != null)
            {
                rb.linearVelocity = new Vector3(0f, rb.linearVelocity.y, 0f);
            }

            AtualizarPosicaoChicote3D();
            GirarParaAlvo(alvoAtual.transform.position);

            if (controleAcao.action.WasPressedThisFrame())
            {
                alvoAtual.ReceberForca();
            }
            return;
        }

        if (isAiming && Camera.main != null)
        {
            Ray ray = Camera.main.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));
            alvoDetectadoNaMira = null;

            if (Physics.Raycast(ray, out RaycastHit hit, alcanceMaximoGancho, ~0, QueryTriggerInteraction.Ignore))
            {
                if (hit.collider.CompareTag("GanchoTeia"))
                {
                    alvoDetectadoNaMira = hit.collider.GetComponentInParent<GanchoModular>();
                }
            }

            if (uiMiraGancho != null) uiMiraGancho.SetActive(alvoDetectadoNaMira != null);

            if (alvoDetectadoNaMira != null && controleAcao.action.WasPressedThisFrame())
            {
                IniciarMinigame(alvoDetectadoNaMira);
            }
        }
        else
        {
            alvoDetectadoNaMira = null;
            if (uiMiraGancho != null && uiMiraGancho.activeSelf) uiMiraGancho.SetActive(false);
        }
    }

    private void AtualizarPosicaoChicote3D()
    {
        if (chicote3D == null || alvoAtual == null) return;

        Transform origemMao = maoChicote != null ? maoChicote : transform;
        Transform destinoFixacao = alvoAtual.pontoDeFixacao != null ? alvoAtual.pontoDeFixacao : alvoAtual.transform;

        Vector3 posInicial = origemMao.position;
        Vector3 posFinal = destinoFixacao.position;
        float distancia = Vector3.Distance(posInicial, posFinal);

        chicote3D.position = (posInicial + posFinal) * 0.5f;

        Vector3 direcao = posFinal - posInicial;
        if (direcao.sqrMagnitude > 0.0001f)
        {
            chicote3D.rotation = Quaternion.LookRotation(direcao) * Quaternion.Euler(90f, 0f, 0f);
        }

        float escalaComprimentoY = dividirEscalaYPorDois ? (distancia * 0.5f) : distancia;
        chicote3D.localScale = new Vector3(grossuraChicoteXZ, escalaComprimentoY, grossuraChicoteXZ);
    }

    private void IniciarMinigame(GanchoModular alvo)
    {
        isHooked = true;
        alvoAtual = alvo;
        alvoDetectadoNaMira = null;

        if (uiMiraGancho != null) uiMiraGancho.SetActive(false);

        if (scriptMovimento != null)
        {
            scriptMovimento.currentSpeed = 0f;
            scriptMovimento.enabled = false;
        }
        if (scriptCombate != null) scriptCombate.enabled = false;
        if (rb != null) rb.linearVelocity = Vector3.zero;

        if (chicote3D != null)
        {
            chicote3D.gameObject.SetActive(true);
            AtualizarPosicaoChicote3D();
        }

        if (anim != null) anim.SetTrigger("WhipCast");

        alvo.ComecarMinigame(this);
    }

    public void VencerMinigame()
    {
        isHooked = false;
        alvoDetectadoNaMira = null;

        if (chicote3D != null) chicote3D.gameObject.SetActive(false);
        if (scriptMovimento != null) scriptMovimento.enabled = true;
        if (scriptCombate != null) scriptCombate.enabled = true;

        if (anim != null) anim.SetTrigger("WhipSuccess");
        alvoAtual = null;
    }

    public void FalharMinigame()
    {
        isHooked = false;
        alvoDetectadoNaMira = null;

        if (chicote3D != null) chicote3D.gameObject.SetActive(false);
        if (scriptMovimento != null) scriptMovimento.enabled = true;
        if (scriptCombate != null) scriptCombate.enabled = true;

        if (anim != null) anim.SetTrigger("WhipFail");

        if (alvoAtual != null) alvoAtual.CancelarMinigame();
        alvoAtual = null;
    }

    private void CancelarGanchoForcado()
    {
        isAiming = false;
        alvoDetectadoNaMira = null;
        if (uiMiraGancho != null) uiMiraGancho.SetActive(false);

        if (isHooked)
        {
            FalharMinigame();
        }
    }

    private void GirarParaAlvo(Vector3 posicaoAlvo)
    {
        Vector3 direcao = posicaoAlvo - transform.position;
        direcao.y = 0f;
        if (direcao.sqrMagnitude > 0.001f)
        {
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(direcao), 15f * Time.deltaTime);
        }
    }

    void OnDrawGizmosSelected()
    {
        Transform origem = maoChicote != null ? maoChicote : transform;
        Gizmos.color = new Color(0f, 0.85f, 1f, 0.5f);
        Gizmos.DrawRay(origem.position, transform.forward * Mathf.Min(alcanceMaximoGancho, 15f));
    }
}