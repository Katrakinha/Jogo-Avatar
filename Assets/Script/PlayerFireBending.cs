using UnityEngine;
using UnityEngine.InputSystem;
using Unity.Cinemachine;

public class PlayerFireBending : MonoBehaviour
{
    [Header("Referências Entre Scripts")]
    public IdentidadePersonagem identidade;
    public PlayerMovement scriptMovimento;
    public PlayerCombat scriptCombate;

    [Header("Inputs")]
    public InputActionReference controleMirar;
    public InputActionReference controleAtirar;

    [Header("Câmera e UI (Mira)")]
    public GameObject camMiraObj;
    public GameObject camNormalObj;
    public GameObject miraUI;

    [Header("Tiro e Mãos")]
    public GameObject prefabBolaDeFogo;
    public Transform maoDireita;
    public Transform maoEsquerda;
    public float forcaDoTiro = 60f;

    [Header("Cadência de Tiro (Recoil)")]
    public float tempoEntreTiros = 0.4f;
    [SerializeField] private float tempoAlinhamentoTiroLockOn = 0.25f;

    [Header("Referências")]
    public Animator anim;

    private float tiroTimer = 0f;
    private float timerRotacaoTiroLockOn = 0f;
    private bool isAiming = false;
    private bool atirarComDireita = true;
    private Transform mainCam;
    private CinemachinePanTilt panTiltMira;

    void Awake()
    {
        if (identidade == null) identidade = GetComponentInParent<IdentidadePersonagem>();
    }

    void Start()
    {
        if (Camera.main != null) mainCam = Camera.main.transform;

        if (camMiraObj != null)
        {
            panTiltMira = camMiraObj.GetComponent<CinemachinePanTilt>();
            if (panTiltMira != null) panTiltMira.ReferenceFrame = CinemachinePanTilt.ReferenceFrames.World;
            camMiraObj.SetActive(false);
        }

        if (miraUI) miraUI.SetActive(false);
    }

    void OnEnable()
    {
        if (controleMirar != null && controleMirar.action != null) controleMirar.action.Enable();
        if (controleAtirar != null && controleAtirar.action != null) controleAtirar.action.Enable();
    }

    void OnDisable()
    {
        if (controleMirar != null && controleMirar.action != null) controleMirar.action.Disable();
        if (controleAtirar != null && controleAtirar.action != null) controleAtirar.action.Disable();
    }

    void Update()
    {
        if (identidade != null && !identidade.isPlayerControlled)
        {
            if (isAiming)
            {
                EncerrarMiraManual();
            }
            return;
        }

        if (mainCam == null && Camera.main != null) mainCam = Camera.main.transform;
        if (tiroTimer > 0f) tiroTimer -= Time.deltaTime;
        if (timerRotacaoTiroLockOn > 0f) timerRotacaoTiroLockOn -= Time.deltaTime;

        bool lockOnAtivo = LockOnSystem.Instancia != null && LockOnSystem.Instancia.EstaAtivoParaPersonagem(identidade);

        if (lockOnAtivo)
        {
            if (isAiming || (camMiraObj != null && camMiraObj.activeSelf))
            {
                EncerrarMiraManual();
            }

            Transform playerRoot = scriptMovimento != null ? scriptMovimento.transform : transform.root;

            if (timerRotacaoTiroLockOn > 0f)
            {
                Vector3 dirAlvo = LockOnSystem.Instancia.ObterPosicaoMiraAtual() - playerRoot.position;
                dirAlvo.y = 0f;
                if (dirAlvo.sqrMagnitude > 0.005f)
                {
                    Quaternion rotAlvo = Quaternion.LookRotation(dirAlvo.normalized);
                    playerRoot.rotation = Quaternion.Slerp(playerRoot.rotation, rotAlvo, 25f * Time.deltaTime);
                }
            }

            if (controleAtirar != null && controleAtirar.action.WasPressedThisFrame() && tiroTimer <= 0f)
            {
                Vector3 dirAlvo = LockOnSystem.Instancia.ObterPosicaoMiraAtual() - playerRoot.position;
                dirAlvo.y = 0f;
                if (dirAlvo.sqrMagnitude > 0.005f)
                {
                    playerRoot.rotation = Quaternion.LookRotation(dirAlvo.normalized);
                }

                if (anim != null)
                {
                    anim.SetBool("TiroDireita", atirarComDireita);
                    anim.SetTrigger("TiroFogo");
                }

                tiroTimer = tempoEntreTiros;
                timerRotacaoTiroLockOn = tempoAlinhamentoTiroLockOn;
            }

            if (anim != null) anim.SetBool("IsAiming", false);
            return;
        }

        isAiming = controleMirar != null && controleMirar.action.IsPressed();

        PlayerWaterBending scriptAgua = GetComponent<PlayerWaterBending>();
        bool aguaMirando = scriptAgua != null && scriptAgua.controleMirarAgua != null && scriptAgua.controleMirarAgua.action.IsPressed();

        if (isAiming)
        {
            Transform playerRoot = scriptMovimento != null ? scriptMovimento.transform : transform.root;
            if (scriptMovimento != null) scriptMovimento.isAiming = true;
            if (scriptCombate != null) scriptCombate.enabled = false;

            if (camMiraObj && !camMiraObj.activeSelf)
            {
                camMiraObj.SetActive(true);

                if (panTiltMira == null) panTiltMira = camMiraObj.GetComponent<CinemachinePanTilt>();
                if (panTiltMira != null && mainCam != null)
                {
                    panTiltMira.ReferenceFrame = CinemachinePanTilt.ReferenceFrames.World;

                    float cameraPan = mainCam.eulerAngles.y;
                    float cameraTilt = mainCam.eulerAngles.x;

                    if (cameraTilt > 180f) cameraTilt -= 360f;

                    panTiltMira.PanAxis.Value = cameraPan;
                    panTiltMira.TiltAxis.Value = cameraTilt;
                }
            }

            if (miraUI && !miraUI.activeSelf) miraUI.SetActive(true);

            if (panTiltMira != null)
            {
                Quaternion rotacaoAlvo = Quaternion.Euler(0f, panTiltMira.PanAxis.Value, 0f);
                playerRoot.rotation = Quaternion.Slerp(playerRoot.rotation, rotacaoAlvo, 25f * Time.deltaTime);
            }

            if (controleAtirar != null && controleAtirar.action.WasPressedThisFrame() && tiroTimer <= 0f)
            {
                if (anim != null)
                {
                    anim.SetBool("TiroDireita", atirarComDireita);
                    anim.SetTrigger("TiroFogo");
                }
                tiroTimer = tempoEntreTiros;
            }
        }
        else if (!aguaMirando)
        {
            if (scriptMovimento != null) scriptMovimento.isAiming = false;
            if (scriptCombate != null) scriptCombate.enabled = true;
            if (camMiraObj && camMiraObj.activeSelf) camMiraObj.SetActive(false);
            if (miraUI && miraUI.activeSelf) miraUI.SetActive(false);
        }

        if (controleMirar != null && controleMirar.action.WasReleasedThisFrame() && !aguaMirando)
        {
            if (camNormalObj != null)
            {
                camNormalObj.SetActive(false);
                camNormalObj.SetActive(true);
            }
        }

        if (anim != null) anim.SetBool("IsAiming", isAiming);
    }

    private void EncerrarMiraManual()
    {
        isAiming = false;
        if (scriptMovimento != null) scriptMovimento.isAiming = false;
        if (scriptCombate != null) scriptCombate.enabled = true;
        if (camMiraObj && camMiraObj.activeSelf) camMiraObj.SetActive(false);
        if (miraUI && miraUI.activeSelf) miraUI.SetActive(false);
        if (anim != null) anim.SetBool("IsAiming", false);
    }

    public void DispararBolaDeFogoEvent()
    {
        Transform maoAtual = atirarComDireita ? maoDireita : maoEsquerda;
        atirarComDireita = !atirarComDireita;

        Vector3 pontoAlvo;
        bool lockOnAtivo = LockOnSystem.Instancia != null && LockOnSystem.Instancia.EstaAtivoParaPersonagem(identidade);

        if (lockOnAtivo)
        {
            pontoAlvo = LockOnSystem.Instancia.ObterPosicaoMiraAtual();

            Transform playerRoot = scriptMovimento != null ? scriptMovimento.transform : transform.root;
            Vector3 dirOlhar = pontoAlvo - playerRoot.position;
            dirOlhar.y = 0f;
            if (dirOlhar.sqrMagnitude > 0.005f)
            {
                playerRoot.rotation = Quaternion.LookRotation(dirOlhar.normalized);
            }
        }
        else
        {
            Ray ray = Camera.main.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));
            if (Physics.Raycast(ray, out RaycastHit hit, 100f)) pontoAlvo = hit.point;
            else pontoAlvo = ray.GetPoint(100f);
        }

        if (prefabBolaDeFogo != null && maoAtual != null)
        {
            GameObject bolaDeFogo = Instantiate(prefabBolaDeFogo, maoAtual.position, Quaternion.identity);
            Vector3 direcaoTiro = (pontoAlvo - maoAtual.position).normalized;
            bolaDeFogo.transform.forward = direcaoTiro;

            Rigidbody rbFogo = bolaDeFogo.GetComponent<Rigidbody>();
            if (rbFogo != null) rbFogo.AddForce(direcaoTiro * forcaDoTiro, ForceMode.Impulse);
        }
    }
}