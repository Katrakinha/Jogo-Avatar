using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;

public enum EixoChicote
{
    Y,
    Z,
    X
}

public class PlayerWaterHook : MonoBehaviour
{
    [Header("Inputs")]
    public InputActionReference controleMirar;
    public InputActionReference controleAcao;

    [Header("Referencias do Jogador")]
    public IdentidadePersonagem identidade;
    public Animator anim;
    public PlayerMovement scriptMovimento;
    public PlayerCombat scriptCombate;
    public Transform maoChicote;

    [Header("Restricao de Dobra")]
    [SerializeField] private bool exigirEstadoAvatarSeForAang = true;

    [Header("UI e Camera da Mira")]
    public GameObject uiMiraGancho;
    [SerializeField] private GameObject cameraMiraParaDesativarAoPuxar;
    [SerializeField] private bool exigirSoltarMiraAposPuxar = true;
    [SerializeField] private UnityEvent aoIniciarPuxao;
    [SerializeField] private UnityEvent aoEncerrarPuxao;

    [Header("Camera Travada de Foco no Puxao (Katara + Gancho)")]
    [SerializeField] private Transform cameraFocoPuxao;
    [SerializeField] private bool travarControleCameraAoPuxar = true;
    [SerializeField] private Vector3 offsetCameraPuxao = new Vector3(2.4f, 2.1f, -4.4f);
    [SerializeField, Range(0f, 1f)] private float pesoFocoNoGancho = 0.55f;
    [SerializeField] private Vector3 offsetPontoOlharPuxao = new Vector3(0f, 0.9f, 0f);
    [SerializeField, Min(0f)] private float suavizacaoCameraPuxao = 10f;

    [Header("Configuracoes do Chicote (Objeto 3D)")]
    public Transform chicote3D;
    public float alcanceMaximoGancho = 80f;
    public float grossuraChicoteXZ = 0.35f;
    public bool dividirEscalaYPorDois = true;

    [Header("Ajuste Fino Visual do Chicote")]
    [SerializeField] private bool autoAjustarComprimentoPelaMalha = true;
    [SerializeField] private bool autoCentralizarPivoDaMalha = true;
    [SerializeField] private bool desacoplarChicoteNaCena = true;
    [SerializeField] private EixoChicote eixoComprimento = EixoChicote.Y;
    [SerializeField] private bool usarGrossuraDoInspector = true;
    [SerializeField] private Vector3 offsetOrigemMao = Vector3.zero;
    [SerializeField] private Vector3 offsetDestinoGancho = Vector3.zero;
    [SerializeField] private float recuoInicio = 0f;
    [SerializeField] private float recuoFim = 0f;
    [SerializeField] private Vector3 rotacaoOffsetEuler = new Vector3(90f, 0f, 0f);
    [SerializeField] private bool pivoNaBase = false;
    [SerializeField, Min(0.05f)] private float multiplicadorGrossuraX = 1f;
    [SerializeField, Min(0.05f)] private float multiplicadorGrossuraZ = 1f;
    [SerializeField, Min(0.05f)] private float multiplicadorComprimento = 1f;

    [Header("Movimento e Tensao do Chicote no Puxao")]
    [SerializeField] private float velocidadeGiroNoEixo = 360f;
    [SerializeField, Min(0f)] private float amplitudePulsoGrossura = 0.08f;
    [SerializeField, Min(0f)] private float velocidadePulsoGrossura = 12f;
    [SerializeField, Min(0f)] private float impulsoGrossuraNoPuxao = 0.25f;
    [SerializeField, Min(0.1f)] private float velocidadeRetornoImpulso = 6f;
    [SerializeField, Min(0f)] private float amplitudeBalancoLateral = 0.05f;
    [SerializeField, Min(0f)] private float velocidadeBalancoLateral = 14f;

    [Header("Gizmos e Preview Ao Vivo (Editor e Gameplay)")]
    [SerializeField] private bool mostrarGizmos = true;
    [SerializeField] private bool mostrarGizmoCameraPuxao = true;
    [SerializeField] private Transform alvoPreviewGizmo;
    [SerializeField, Min(0.5f)] private float distanciaPreviewGizmo = 6f;
    [SerializeField] private bool atualizarChicoteNoEditor = false;
    [SerializeField] private bool previewAoVivoNoPlay = false;
    [SerializeField] private bool testarCameraPuxaoNoPreview = false;

    public bool EstaSegurandoMira => isAiming && !isHooked;
    public bool EstaUsandoGancho => isHooked && alvoAtual != null;
    public bool EstaMirandoEmGancho => EstaSegurandoMira && alvoDetectadoNaMira != null;

    private bool isAiming = false;
    private bool isHooked = false;
    private bool aguardandoSoltarMira = false;
    private bool cameraTravadaPeloPuxao = false;
    private bool cameraEstavaLiberadaAntesDoPuxao = true;
    private bool previewPlayEstavaAtivo = false;
    private bool cameraPreviewEstavaAtiva = false;
    private float anguloGiroAtual = 0f;
    private float impulsoPuxaoAtual = 0f;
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

        if (cameraFocoPuxao != null)
        {
            cameraFocoPuxao.gameObject.SetActive(false);
        }

        if (chicote3D != null)
        {
            if (!usarGrossuraDoInspector && chicote3D.localScale.x > 0.01f)
            {
                grossuraChicoteXZ = chicote3D.localScale.x;
            }

            if (desacoplarChicoteNaCena && chicote3D.parent != null)
            {
                chicote3D.SetParent(null, true);
            }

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
        EncerrarPreviewPlaySeNecessario();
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
        if (impulsoPuxaoAtual > 0f)
        {
            impulsoPuxaoAtual = Mathf.MoveTowards(impulsoPuxaoAtual, 0f, velocidadeRetornoImpulso * Time.deltaTime);
        }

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

        bool botaoMiraPressionado = controleMirar.action.IsPressed();

        if (isHooked)
        {
            isAiming = false;
            alvoDetectadoNaMira = null;

            if (uiMiraGancho != null && uiMiraGancho.activeSelf)
            {
                uiMiraGancho.SetActive(false);
            }

            if (cameraMiraParaDesativarAoPuxar != null && cameraMiraParaDesativarAoPuxar.activeSelf)
            {
                cameraMiraParaDesativarAoPuxar.SetActive(false);
            }

            if (alvoAtual == null)
            {
                FalharMinigame();
                return;
            }

            if (rb != null)
            {
                rb.linearVelocity = new Vector3(0f, rb.linearVelocity.y, 0f);
            }

            GirarParaAlvo(alvoAtual.transform.position);

            if (controleAcao.action.WasPressedThisFrame())
            {
                impulsoPuxaoAtual = Mathf.Clamp(
                    impulsoPuxaoAtual + impulsoGrossuraNoPuxao,
                    0f,
                    impulsoGrossuraNoPuxao * 2f
                );
                alvoAtual.ReceberForca();
            }
            return;
        }

        if (aguardandoSoltarMira)
        {
            if (!botaoMiraPressionado)
            {
                aguardandoSoltarMira = false;
            }
            else
            {
                isAiming = false;
                alvoDetectadoNaMira = null;
                if (uiMiraGancho != null && uiMiraGancho.activeSelf) uiMiraGancho.SetActive(false);
                if (cameraMiraParaDesativarAoPuxar != null && cameraMiraParaDesativarAoPuxar.activeSelf)
                {
                    cameraMiraParaDesativarAoPuxar.SetActive(false);
                }
                return;
            }
        }

        isAiming = botaoMiraPressionado;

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

    void LateUpdate()
    {
        if (isHooked && alvoAtual != null)
        {
            AtualizarPosicaoChicote3D();

            Transform fixacao = alvoAtual.pontoDeFixacao != null ? alvoAtual.pontoDeFixacao : alvoAtual.transform;
            AtualizarCameraFocoPuxao(fixacao.TransformPoint(offsetDestinoGancho), false);
            return;
        }

        if (previewAoVivoNoPlay)
        {
            AtualizarPreviewAoVivoEmPlay();
        }
        else if (previewPlayEstavaAtivo)
        {
            EncerrarPreviewPlaySeNecessario();
        }
    }

    private void AtualizarPreviewAoVivoEmPlay()
    {
        previewPlayEstavaAtivo = true;

        Vector3 destinoBruto = ObterDestinoPreviewEmTempoReal();
        ObterPontosChicote(destinoBruto, out Vector3 pontoInicio, out Vector3 pontoFim);

        if (chicote3D != null)
        {
            if (desacoplarChicoteNaCena && chicote3D.parent != null)
            {
                chicote3D.SetParent(null, true);
            }

            if (!chicote3D.gameObject.activeSelf)
            {
                chicote3D.gameObject.SetActive(true);
            }

            AplicarTransformChicote(pontoInicio, pontoFim, true);
        }

        if (cameraFocoPuxao != null)
        {
            if (testarCameraPuxaoNoPreview)
            {
                bool acabouDeLigar = !cameraPreviewEstavaAtiva;
                cameraPreviewEstavaAtiva = true;

                if (!cameraFocoPuxao.gameObject.activeSelf)
                {
                    cameraFocoPuxao.gameObject.SetActive(true);
                }

                AtualizarCameraFocoPuxao(destinoBruto, acabouDeLigar);
            }
            else if (cameraPreviewEstavaAtiva)
            {
                cameraPreviewEstavaAtiva = false;
                cameraFocoPuxao.gameObject.SetActive(false);
            }
        }
    }

    private void EncerrarPreviewPlaySeNecessario()
    {
        if (!previewPlayEstavaAtivo) return;

        previewPlayEstavaAtivo = false;

        if (!isHooked && chicote3D != null && chicote3D.gameObject.activeSelf)
        {
            chicote3D.gameObject.SetActive(false);
        }

        if (cameraPreviewEstavaAtiva)
        {
            cameraPreviewEstavaAtiva = false;
            if (!isHooked && cameraFocoPuxao != null)
            {
                cameraFocoPuxao.gameObject.SetActive(false);
            }
        }
    }

    private Vector3 ObterDestinoPreviewEmTempoReal()
    {
        if (alvoPreviewGizmo != null)
        {
            return alvoPreviewGizmo.TransformPoint(offsetDestinoGancho);
        }

        GanchoModular[] ganchos = FindObjectsByType<GanchoModular>(FindObjectsSortMode.None);
        Transform maisProximo = null;
        float menorDistSqr = float.MaxValue;

        for (int i = 0; i < ganchos.Length; i++)
        {
            if (ganchos[i] == null || !ganchos[i].gameObject.activeInHierarchy) continue;

            Transform ponto = ganchos[i].pontoDeFixacao != null ? ganchos[i].pontoDeFixacao : ganchos[i].transform;
            float distSqr = (ponto.position - transform.position).sqrMagnitude;
            if (distSqr < menorDistSqr)
            {
                menorDistSqr = distSqr;
                maisProximo = ponto;
            }
        }

        if (maisProximo != null)
        {
            return maisProximo.TransformPoint(offsetDestinoGancho);
        }

        Transform origem = maoChicote != null ? maoChicote : transform;
        return origem.TransformPoint(offsetOrigemMao) + transform.forward * distanciaPreviewGizmo;
    }

    private void CalcularPoseCameraPuxao(Vector3 posicaoAlvoGancho, out Vector3 posCamera, out Vector3 pontoOlhar)
    {
        Vector3 posKatara = transform.position;
        Vector3 dirHorizontal = posicaoAlvoGancho - posKatara;
        dirHorizontal.y = 0f;

        if (dirHorizontal.sqrMagnitude > 0.0001f)
        {
            dirHorizontal.Normalize();
        }
        else
        {
            dirHorizontal = transform.forward;
        }

        Vector3 direita = Vector3.Cross(Vector3.up, dirHorizontal).normalized;

        posCamera = posKatara
                    + direita * offsetCameraPuxao.x
                    + Vector3.up * offsetCameraPuxao.y
                    + dirHorizontal * offsetCameraPuxao.z;

        pontoOlhar = Vector3.Lerp(posKatara, posicaoAlvoGancho, pesoFocoNoGancho) + offsetPontoOlharPuxao;
    }

    private void AtualizarCameraFocoPuxao(Vector3 posicaoAlvoGancho, bool posicionarImediato)
    {
        if (cameraFocoPuxao == null) return;

        CalcularPoseCameraPuxao(posicaoAlvoGancho, out Vector3 posAlvo, out Vector3 pontoOlhar);
        Vector3 dirOlhar = pontoOlhar - posAlvo;
        Quaternion rotAlvo = dirOlhar.sqrMagnitude > 0.0001f
            ? Quaternion.LookRotation(dirOlhar.normalized, Vector3.up)
            : cameraFocoPuxao.rotation;

        if (posicionarImediato || suavizacaoCameraPuxao <= 0f)
        {
            cameraFocoPuxao.position = posAlvo;
            cameraFocoPuxao.rotation = rotAlvo;
        }
        else
        {
            float t = 1f - Mathf.Exp(-suavizacaoCameraPuxao * Time.deltaTime);
            cameraFocoPuxao.position = Vector3.Lerp(cameraFocoPuxao.position, posAlvo, t);
            cameraFocoPuxao.rotation = Quaternion.Slerp(cameraFocoPuxao.rotation, rotAlvo, t);
        }
    }

    private void ObterPontosChicote(Vector3 destinoBruto, out Vector3 pontoInicio, out Vector3 pontoFim)
    {
        Transform origemMao = maoChicote != null ? maoChicote : transform;
        Vector3 inicioBruto = origemMao.TransformPoint(offsetOrigemMao);

        Vector3 vetor = destinoBruto - inicioBruto;
        float distBruta = vetor.magnitude;
        Vector3 direcao = distBruta > 0.0001f ? (vetor / distBruta) : transform.forward;

        float recuoTotal = Mathf.Max(0f, recuoInicio) + Mathf.Max(0f, recuoFim);
        if (distBruta > recuoTotal + 0.05f)
        {
            pontoInicio = inicioBruto + direcao * recuoInicio;
            pontoFim = destinoBruto - direcao * recuoFim;
        }
        else
        {
            pontoInicio = inicioBruto;
            pontoFim = destinoBruto;
        }
    }

    private void AplicarTransformChicote(Vector3 pontoInicio, Vector3 pontoFim, bool animarEmTempoReal)
    {
        if (chicote3D == null) return;

        Vector3 direcao = pontoFim - pontoInicio;
        float distancia = direcao.magnitude;
        if (distancia <= 0.0001f) return;

        Vector3 dirNormalizada = direcao / distancia;

        if (animarEmTempoReal)
        {
            anguloGiroAtual += velocidadeGiroNoEixo * Time.deltaTime;
        }

        Vector3 eixoLocalComprimento = ObterVetorEixoComprimento();
        Quaternion rotBase = Quaternion.LookRotation(dirNormalizada) * Quaternion.Euler(rotacaoOffsetEuler);
        Quaternion rotGiro = animarEmTempoReal && Mathf.Abs(velocidadeGiroNoEixo) > 0.01f
            ? Quaternion.AngleAxis(anguloGiroAtual, eixoLocalComprimento)
            : Quaternion.identity;

        Quaternion rotFinal = rotBase * rotGiro;
        chicote3D.rotation = rotFinal;

        bool temMalha = CalcularLimitesNativosMalha(out Vector3 centroNativo, out Vector3 tamanhoNativo);
        float comprimentoNativo = ObterComponentePorEixo(tamanhoNativo);

        float escalaComprimentoMundo;
        if (autoAjustarComprimentoPelaMalha && temMalha && comprimentoNativo > 0.0001f)
        {
            escalaComprimentoMundo = (distancia / comprimentoNativo) * multiplicadorComprimento;
        }
        else
        {
            float escalaBase = dividirEscalaYPorDois ? (distancia * 0.5f) : distancia;
            escalaComprimentoMundo = escalaBase * multiplicadorComprimento;
        }

        float pulsoSenoidal = animarEmTempoReal && amplitudePulsoGrossura > 0f
            ? Mathf.Sin(Time.time * velocidadePulsoGrossura) * amplitudePulsoGrossura
            : 0f;
        float fatorPulso = Mathf.Max(0.1f, 1f + pulsoSenoidal + (animarEmTempoReal ? impulsoPuxaoAtual : 0f));

        float grossuraA = grossuraChicoteXZ * multiplicadorGrossuraX * fatorPulso;
        float grossuraB = grossuraChicoteXZ * multiplicadorGrossuraZ * fatorPulso;

        Vector3 escalaMundo = MontarVetorEscalaPorEixo(escalaComprimentoMundo, grossuraA, grossuraB);

        if (chicote3D.parent != null)
        {
            Vector3 escalaPai = chicote3D.parent.lossyScale;
            chicote3D.localScale = new Vector3(
                escalaMundo.x / Mathf.Max(0.0001f, Mathf.Abs(escalaPai.x)),
                escalaMundo.y / Mathf.Max(0.0001f, Mathf.Abs(escalaPai.y)),
                escalaMundo.z / Mathf.Max(0.0001f, Mathf.Abs(escalaPai.z))
            );
        }
        else
        {
            chicote3D.localScale = escalaMundo;
        }

        Vector3 centroDesejado = (pontoInicio + pontoFim) * 0.5f;

        if (animarEmTempoReal && amplitudeBalancoLateral > 0f)
        {
            Vector3 lateral = Vector3.Cross(Vector3.up, dirNormalizada);
            if (lateral.sqrMagnitude < 0.001f) lateral = Vector3.right;
            lateral.Normalize();

            float deslocamento = Mathf.Sin(Time.time * velocidadeBalancoLateral) * amplitudeBalancoLateral * (1f + impulsoPuxaoAtual * 2f);
            centroDesejado += lateral * deslocamento;
        }

        if (autoCentralizarPivoDaMalha && temMalha)
        {
            Vector3 offsetCentroMundo = rotFinal * Vector3.Scale(centroNativo, escalaMundo);
            chicote3D.position = centroDesejado - offsetCentroMundo;
        }
        else
        {
            chicote3D.position = pivoNaBase ? pontoInicio : centroDesejado;
        }
    }

    private void AtualizarPosicaoChicote3D()
    {
        if (chicote3D == null || alvoAtual == null) return;

        Transform destinoFixacao = alvoAtual.pontoDeFixacao != null ? alvoAtual.pontoDeFixacao : alvoAtual.transform;
        Vector3 destinoBruto = destinoFixacao.TransformPoint(offsetDestinoGancho);

        ObterPontosChicote(destinoBruto, out Vector3 pontoInicio, out Vector3 pontoFim);
        AplicarTransformChicote(pontoInicio, pontoFim, true);
    }

    private void IniciarMinigame(GanchoModular alvo)
    {
        EncerrarPreviewPlaySeNecessario();

        isHooked = true;
        isAiming = false;
        anguloGiroAtual = 0f;
        impulsoPuxaoAtual = impulsoGrossuraNoPuxao;
        alvoAtual = alvo;
        alvoDetectadoNaMira = null;

        if (uiMiraGancho != null) uiMiraGancho.SetActive(false);

        if (cameraMiraParaDesativarAoPuxar != null)
        {
            cameraMiraParaDesativarAoPuxar.SetActive(false);
        }

        if (travarControleCameraAoPuxar && GameplayLockManager.Instance != null)
        {
            cameraEstavaLiberadaAntesDoPuxao = GameplayLockManager.Instance.ConsultarMecanica(MecanicaJogo.Camera);
            GameplayLockManager.Instance.TravarMecanica(MecanicaJogo.Camera);
            cameraTravadaPeloPuxao = true;
        }

        if (cameraFocoPuxao != null)
        {
            Transform fixacao = alvo.pontoDeFixacao != null ? alvo.pontoDeFixacao : alvo.transform;
            AtualizarCameraFocoPuxao(fixacao.TransformPoint(offsetDestinoGancho), true);
            cameraFocoPuxao.gameObject.SetActive(true);
        }

        if (scriptMovimento != null)
        {
            scriptMovimento.currentSpeed = 0f;
            scriptMovimento.enabled = false;
        }
        if (scriptCombate != null) scriptCombate.enabled = false;
        if (rb != null) rb.linearVelocity = Vector3.zero;

        if (chicote3D != null)
        {
            if (desacoplarChicoteNaCena && chicote3D.parent != null)
            {
                chicote3D.SetParent(null, true);
            }
            chicote3D.gameObject.SetActive(true);
            AtualizarPosicaoChicote3D();
        }

        if (anim != null) anim.SetTrigger("WhipCast");

        aoIniciarPuxao?.Invoke();
        alvo.ComecarMinigame(this);
    }

    public void VencerMinigame()
    {
        EncerrarEstadoPuxao("WhipSuccess", false);
    }

    public void FalharMinigame()
    {
        EncerrarEstadoPuxao("WhipFail", true);
    }

    private void EncerrarEstadoPuxao(string triggerAnimacao, bool cancelarNoAlvo)
    {
        isHooked = false;
        isAiming = false;
        impulsoPuxaoAtual = 0f;
        alvoDetectadoNaMira = null;

        if (exigirSoltarMiraAposPuxar && controleMirar != null && controleMirar.action.IsPressed())
        {
            aguardandoSoltarMira = true;
        }

        if (chicote3D != null) chicote3D.gameObject.SetActive(false);
        if (scriptMovimento != null) scriptMovimento.enabled = true;
        if (scriptCombate != null) scriptCombate.enabled = true;

        if (cameraFocoPuxao != null)
        {
            cameraFocoPuxao.gameObject.SetActive(false);
        }

        RestaurarTravaDeCamera();

        if (anim != null && !string.IsNullOrEmpty(triggerAnimacao))
        {
            anim.SetTrigger(triggerAnimacao);
        }

        if (cancelarNoAlvo && alvoAtual != null)
        {
            alvoAtual.CancelarMinigame();
        }

        alvoAtual = null;
        aoEncerrarPuxao?.Invoke();
    }

    private void RestaurarTravaDeCamera()
    {
        if (!cameraTravadaPeloPuxao) return;

        cameraTravadaPeloPuxao = false;
        if (GameplayLockManager.Instance != null && cameraEstavaLiberadaAntesDoPuxao)
        {
            GameplayLockManager.Instance.LiberarMecanica(MecanicaJogo.Camera);
        }
    }

    private void CancelarGanchoForcado()
    {
        isAiming = false;
        aguardandoSoltarMira = false;
        alvoDetectadoNaMira = null;
        if (uiMiraGancho != null) uiMiraGancho.SetActive(false);

        if (isHooked)
        {
            FalharMinigame();
        }
        else
        {
            if (cameraFocoPuxao != null && cameraFocoPuxao.gameObject.activeSelf && !cameraPreviewEstavaAtiva)
            {
                cameraFocoPuxao.gameObject.SetActive(false);
            }
            RestaurarTravaDeCamera();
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

    private Vector3 ObterVetorEixoComprimento()
    {
        switch (eixoComprimento)
        {
            case EixoChicote.Z: return Vector3.forward;
            case EixoChicote.X: return Vector3.right;
            default: return Vector3.up;
        }
    }

    private float ObterComponentePorEixo(Vector3 vetor)
    {
        switch (eixoComprimento)
        {
            case EixoChicote.Z: return vetor.z;
            case EixoChicote.X: return vetor.x;
            default: return vetor.y;
        }
    }

    private Vector3 MontarVetorEscalaPorEixo(float comprimento, float grossuraA, float grossuraB)
    {
        switch (eixoComprimento)
        {
            case EixoChicote.Z: return new Vector3(grossuraA, grossuraB, comprimento);
            case EixoChicote.X: return new Vector3(comprimento, grossuraA, grossuraB);
            default: return new Vector3(grossuraA, comprimento, grossuraB);
        }
    }

    private bool CalcularLimitesNativosMalha(out Vector3 centroLocal, out Vector3 tamanhoLocal)
    {
        centroLocal = Vector3.zero;
        tamanhoLocal = Vector3.zero;
        if (chicote3D == null) return false;

        bool encontrou = false;
        Bounds limitesCombinados = new Bounds();

        MeshFilter[] filtros = chicote3D.GetComponentsInChildren<MeshFilter>(true);
        for (int i = 0; i < filtros.Length; i++)
        {
            MeshFilter mf = filtros[i];
            if (mf == null || mf.sharedMesh == null) continue;
            AcumularBoundsNaRaiz(mf.transform, mf.sharedMesh.bounds, ref encontrou, ref limitesCombinados);
        }

        SkinnedMeshRenderer[] skinned = chicote3D.GetComponentsInChildren<SkinnedMeshRenderer>(true);
        for (int i = 0; i < skinned.Length; i++)
        {
            SkinnedMeshRenderer smr = skinned[i];
            if (smr == null || smr.sharedMesh == null) continue;
            AcumularBoundsNaRaiz(smr.transform, smr.sharedMesh.bounds, ref encontrou, ref limitesCombinados);
        }

        if (!encontrou) return false;

        centroLocal = limitesCombinados.center;
        tamanhoLocal = limitesCombinados.size;
        return true;
    }

    private void AcumularBoundsNaRaiz(Transform alvo, Bounds boundsLocais, ref bool encontrou, ref Bounds combinado)
    {
        Matrix4x4 matriz = ObterMatrizRelativaSemEscalaRaiz(alvo, chicote3D);
        Vector3 min = boundsLocais.min;
        Vector3 max = boundsLocais.max;

        for (int x = 0; x <= 1; x++)
        {
            for (int y = 0; y <= 1; y++)
            {
                for (int z = 0; z <= 1; z++)
                {
                    Vector3 canto = new Vector3(
                        x == 0 ? min.x : max.x,
                        y == 0 ? min.y : max.y,
                        z == 0 ? min.z : max.z
                    );
                    Vector3 pontoNaRaiz = matriz.MultiplyPoint3x4(canto);

                    if (!encontrou)
                    {
                        combinado = new Bounds(pontoNaRaiz, Vector3.zero);
                        encontrou = true;
                    }
                    else
                    {
                        combinado.Encapsulate(pontoNaRaiz);
                    }
                }
            }
        }
    }

    private Matrix4x4 ObterMatrizRelativaSemEscalaRaiz(Transform filho, Transform raiz)
    {
        Matrix4x4 matriz = Matrix4x4.identity;
        Transform atual = filho;

        while (atual != null && atual != raiz)
        {
            Matrix4x4 local = Matrix4x4.TRS(atual.localPosition, atual.localRotation, atual.localScale);
            matriz = local * matriz;
            atual = atual.parent;
        }

        return matriz;
    }

    [ContextMenu("Preview Chicote (Mostrar na Cena)")]
    private void ContextMostrarPreviewChicote()
    {
        if (chicote3D == null) return;

        Transform origem = maoChicote != null ? maoChicote : transform;
        Vector3 destinoBruto = alvoPreviewGizmo != null
            ? alvoPreviewGizmo.TransformPoint(offsetDestinoGancho)
            : origem.TransformPoint(offsetOrigemMao) + transform.forward * distanciaPreviewGizmo;

        ObterPontosChicote(destinoBruto, out Vector3 inicio, out Vector3 fim);
        chicote3D.gameObject.SetActive(true);
        AplicarTransformChicote(inicio, fim, false);
    }

    [ContextMenu("Preview Chicote (Esconder)")]
    private void ContextEsconderPreviewChicote()
    {
        if (chicote3D != null)
        {
            chicote3D.gameObject.SetActive(false);
        }
    }

    void OnDrawGizmosSelected()
    {
        if (!mostrarGizmos) return;

        Transform origem = maoChicote != null ? maoChicote : transform;
        Vector3 origemComOffset = origem.TransformPoint(offsetOrigemMao);

        Vector3 destinoBruto;
        if (Application.isPlaying && isHooked && alvoAtual != null)
        {
            Transform fixacao = alvoAtual.pontoDeFixacao != null ? alvoAtual.pontoDeFixacao : alvoAtual.transform;
            destinoBruto = fixacao.TransformPoint(offsetDestinoGancho);
        }
        else if (alvoPreviewGizmo != null)
        {
            destinoBruto = alvoPreviewGizmo.TransformPoint(offsetDestinoGancho);
        }
        else
        {
            destinoBruto = origemComOffset + transform.forward * distanciaPreviewGizmo;
        }

        ObterPontosChicote(destinoBruto, out Vector3 inicio, out Vector3 fim);

        if (!Application.isPlaying && atualizarChicoteNoEditor && chicote3D != null && chicote3D.gameObject.activeInHierarchy)
        {
            AplicarTransformChicote(inicio, fim, false);
        }

        Gizmos.color = new Color(0f, 0.85f, 1f, 0.9f);
        Gizmos.DrawWireSphere(origemComOffset, 0.12f);

        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(destinoBruto, 0.15f);

        Gizmos.color = Color.cyan;
        Gizmos.DrawLine(inicio, fim);

        Vector3 dir = fim - inicio;
        float dist = dir.magnitude;
        if (dist > 0.01f)
        {
            Matrix4x4 matrizAntiga = Gizmos.matrix;
            Vector3 centro = (inicio + fim) * 0.5f;
            Quaternion rot = Quaternion.LookRotation(dir.normalized) * Quaternion.Euler(rotacaoOffsetEuler);
            Vector3 escalaVisual = MontarVetorEscalaPorEixo(
                dist * multiplicadorComprimento,
                grossuraChicoteXZ * multiplicadorGrossuraX,
                grossuraChicoteXZ * multiplicadorGrossuraZ
            );

            Gizmos.matrix = Matrix4x4.TRS(centro, rot, escalaVisual);
            Gizmos.color = new Color(0.15f, 0.75f, 1f, 0.2f);
            Gizmos.DrawCube(Vector3.zero, Vector3.one);
            Gizmos.color = new Color(0.2f, 0.95f, 1f, 0.9f);
            Gizmos.DrawWireCube(Vector3.zero, Vector3.one);
            Gizmos.matrix = matrizAntiga;
        }

        if (mostrarGizmoCameraPuxao)
        {
            CalcularPoseCameraPuxao(destinoBruto, out Vector3 posCam, out Vector3 pontoOlhar);
            Gizmos.color = Color.magenta;
            Gizmos.DrawWireSphere(posCam, 0.25f);
            Gizmos.DrawLine(posCam, pontoOlhar);
            Gizmos.DrawWireSphere(pontoOlhar, 0.18f);

            Vector3 dirCam = pontoOlhar - posCam;
            if (dirCam.sqrMagnitude > 0.01f)
            {
                Matrix4x4 matrizAntiga = Gizmos.matrix;
                Gizmos.matrix = Matrix4x4.TRS(posCam, Quaternion.LookRotation(dirCam.normalized, Vector3.up), Vector3.one);
                Gizmos.color = new Color(1f, 0.25f, 0.85f, 0.65f);
                Gizmos.DrawFrustum(Vector3.zero, 45f, 2.2f, 0.2f, 16f / 9f);
                Gizmos.matrix = matrizAntiga;
            }
        }
    }
}