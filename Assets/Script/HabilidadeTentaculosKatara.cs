using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.AI;
using System.Collections;
using System.Collections.Generic;

public class HabilidadeTentaculosKatara : MonoBehaviour
{
    [Header("Controle (Botao Bolinha)")]
    public InputActionReference controleTentaculos;

    [Header("Referencias do Personagem")]
    public IdentidadePersonagem identidade;
    public PlayerMovement scriptMovimento;
    public PlayerCombat scriptCombate;
    public Animator anim;
    public Transform pontoDeCamera;

    [Header("Trava Total de Movimento")]
    [SerializeField] private bool desativarScriptsDeMovimentoECombate = true;
    [SerializeField] private bool travarNoGameplayLockManager = true;
    [SerializeField] private bool travarTrocaDePersonagem = false;
    [SerializeField] private bool travarPosicaoHorizontalXZ = true;
    [SerializeField] private bool desativarRootMotionNaHabilidade = true;

    [Header("Arco de Carregamento LEGO 3D (Opcional)")]
[SerializeField] private ArcoCarregamentoLegoUI arcoCarregamento3D;
[SerializeField, Min(0.05f)] private float duracaoCarregamentoArco = 1.4f;
[SerializeField] private float tempoMedidoAteConfirmar = 0f;
    

    [Header("Parametros do Animator (Sem Travar no Segurar)")]
    public string nomeEstadoIdle = "Locomotion";
    public string nomeEstadoPrimeiraAnim = "";
    public string triggerIniciarCarregamento = "";
    public string boolCarregando = "isChargingTentacles";
    public string triggerConfirmouTentaculos = "TentaclesConfirmed";
    public string triggerDescerBater = "TentaclesSlam";

    [Header("1. Tamanhos (Base e Tentaculo Unico Distorcido)")]
    public GameObject objetoBaseAguaProprio;
    public GameObject prefabModeloAgua;
    public float tamanhoBaseX_Z = 12.0f;
    public float alturaBaseY = 2.0f;
    public float offsetAlturaBaseChao = 0.0f;
    public float distanciaSaidaNaBase = 3.5f;
    public float grossuraBaseTentaculo = 1.8f;
    public float grossuraPontaTentaculo = 0.35f;

    [Header("2. Ajuste da Curva do Tentaculo no Idle (Gizmo Amarelo)")]
    public bool mostrarGizmosNaCena = true;
    public Transform[] pontosAlvoDosTentaculos;
    [Range(0.1f, 0.9f)]
    public float alturaDaBarrigaNaCurva = 0.65f;
    public float forcaBarrigaLateral = -3.5f;
    public float elevacaoExtraBarriga = 2.5f;
    public float curvaturaEmS = 2.0f;
    public float velocidadeOndulacao = 3.5f;
    public float amplitudeOndulacao = 1.8f;

    [Header("3. Camera Cinematografica")]
    public Vector3 deslocamentoCameraLocal = new Vector3(0f, 2.5f, -7.0f);
    public float velocidadeTransicaoCamera = 5f;

    [Header("4. Dinamica de Bote, Subida Alta e Chicotada")]
    public GameObject vfxSplashChao;
    public GameObject vfxExplosaoImpacto;
    public float raioBuscaInimigos = 25.0f;
    public float distanciaEsticarAgarraoVazio = 16.0f;
    public float alturaRenteAoChaoNoAgarrao = 2.0f;
    public float velocidadeEsticarAgarrao = 45f;
    public float alturaExtraAoSubir = 15.0f;
    public float aberturaAoSubir = 15.0f;
    public float duracaoDaSubida = 0.38f;
    public float tempoSegurandoNoTopo = 0.22f;
    public float distanciaBaterNoChao = 22.0f;
    public float alturaMinimaBaterNoChao = 1.2f;
    public float duracaoChicotadaDescida = 0.28f;
    public bool descerAutomaticoAposSubir = true;
    public float danoDoSlam = 30f;
    public float knockbackDoSlam = 6f;
    public float raioDanoExtraNoChao = 5.0f;
    public float tempoSegurancaMaxima = 7.0f;

    private enum FaseHabilidade
    {
        Inativa,
        SegurandoParaCriar,
        TentaculosOndulando,
        IndoAgarrar,
        SubindoInimigos,
        BatendoNoChao
    }

    private FaseHabilidade faseAtual = FaseHabilidade.Inativa;

    private class DadosTentaculoUnico
    {
        public Transform objetoTentaculo;
        public Mesh malhaDeformavel;
        public Vector3[] verticesAtuais;
        public Transform pontoVazioRef;
        public float anguloBaseGraus;
        public float sementeAleatoria;
        public Vector3 posBaseMundo;
        public Vector3 posPontaAtual;
        public Vector3 posPontaAlvo;
        public Vector3 posPontaInicioFase;
        public Vector3 p1Atual;
        public Vector3 p2Atual;
        public float progressoFase;
        public UniversalEnemy inimigoPreso;
        public NavMeshAgent agentInimigoPreso;
        public bool jaBateuNoChao;
    }

    private List<DadosTentaculoUnico> listaTentaculos = new List<DadosTentaculoUnico>();
    private Transform containerBaseAtiva;
    private bool baseEhObjetoDaCena = false;
    private Material[] materiaisAgua;
    private UnityEngine.Rendering.ShadowCastingMode modoSombraAgua;

    private const int ANEIS_MALHA_UNICA = 18;
    private const int LADOS_CILINDRO = 10;

    private Vector3 posOriginalCameraLocal;
    private bool cameraGuardada = false;
    private bool afastarCamera = false;
    private float timerFaseAtual = 0f;
    private float timerSeguranca = 0f;
    private Rigidbody rb;

    private bool travaTotalAtiva = false;
    private bool movimentoEstavaAtivoAntes = true;
    private bool combateEstavaAtivoAntes = true;
    private bool rootMotionEstavaAtivoAntes = false;
    private bool lockMovimentoEstavaLiberadoAntes = true;
    private bool lockPuloEstavaLiberadoAntes = true;
    private bool lockTrocaEstavaLiberadoAntes = true;
    private Vector3 posicaoTravadaMundo;
    private Quaternion rotacaoTravadaMundo;

    void Awake()
    {
        rb = GetComponent<Rigidbody>();
        if (identidade == null) identidade = GetComponent<IdentidadePersonagem>();
        if (scriptMovimento == null) scriptMovimento = GetComponent<PlayerMovement>();
        if (scriptCombate == null) scriptCombate = GetComponent<PlayerCombat>();
        if (anim == null) anim = GetComponentInChildren<Animator>();

        if (pontoDeCamera == null && identidade != null && identidade.pontoDeCamera != null)
        {
            pontoDeCamera = identidade.pontoDeCamera;
        }

        if (pontoDeCamera != null)
        {
            posOriginalCameraLocal = pontoDeCamera.localPosition;
            cameraGuardada = true;
        }

        if (objetoBaseAguaProprio != null && objetoBaseAguaProprio.scene.IsValid())
        {
            baseEhObjetoDaCena = true;
            objetoBaseAguaProprio.SetActive(false);
        }

        ExtrairMaterialAgua();
    }

    void OnEnable()
    {
        if (controleTentaculos != null && controleTentaculos.action != null)
        {
            controleTentaculos.action.Enable();
        }
    }

    void OnDisable()
    {
        if (controleTentaculos != null && controleTentaculos.action != null)
        {
            controleTentaculos.action.Disable();
        }
        FinalizarOuCancelarTudo(false);
    }

    private void ExtrairMaterialAgua()
    {
        GameObject fonte = prefabModeloAgua;
        if (fonte == null && objetoBaseAguaProprio != null) fonte = objetoBaseAguaProprio;
        if (fonte == null && scriptCombate != null)
        {
            if (scriptCombate.prefabProjetilAgua != null) fonte = scriptCombate.prefabProjetilAgua.gameObject;
            else if (scriptCombate.prefabBolaAgua != null) fonte = scriptCombate.prefabBolaAgua.gameObject;
        }

        if (fonte != null)
        {
            MeshRenderer mr = fonte.GetComponentInChildren<MeshRenderer>(true);
            if (mr != null)
            {
                materiaisAgua = mr.sharedMaterials;
                modoSombraAgua = mr.shadowCastingMode;
            }
        }
    }

    void Update()
    {
        AtualizarPosicaoCamera();

        if (identidade != null && !identidade.isPlayerControlled)
        {
            if (faseAtual != FaseHabilidade.Inativa || travaTotalAtiva)
            {
                FinalizarOuCancelarTudo(false);
            }
            return;
        }

        if (EstaPertoDeConstrucaoLego())
        {
            if (faseAtual != FaseHabilidade.Inativa || travaTotalAtiva)
            {
                FinalizarOuCancelarTudo(true);
            }
            return;
        }

        if (faseAtual == FaseHabilidade.Inativa)
        {
            if (BotaoBolinhaFoiApertadoNesteFrame() && PodeIniciarHabilidade())
            {
                IniciarCarregamento();
            }
        }
        else if (faseAtual == FaseHabilidade.SegurandoParaCriar)
        {
            ManterPersonagemTravadoNoLugar();
            timerFaseAtual += Time.deltaTime;

            if (arcoCarregamento3D != null)
{
    arcoCarregamento3D.AtualizarProgresso(timerFaseAtual / Mathf.Max(0.05f, duracaoCarregamentoArco));
}

            if (timerFaseAtual > 0.06f && anim != null && !string.IsNullOrEmpty(boolCarregando))
            {
                anim.SetBool(boolCarregando, false);
            }

            if (!BotaoBolinhaEstaSegurado())
            {
                FinalizarOuCancelarTudo(true);
            }
        }
        else
        {
            ManterPersonagemTravadoNoLugar();

            timerSeguranca += Time.deltaTime;
            if (timerSeguranca >= tempoSegurancaMaxima)
            {
                FinalizarOuCancelarTudo(false);
                return;
            }

            AtualizarPocaETentaculos();
        }
    }

    void FixedUpdate()
    {
        if (faseAtual == FaseHabilidade.Inativa || !travaTotalAtiva) return;

        ManterPersonagemTravadoNoLugar();
    }

    private bool EstaPertoDeConstrucaoLego()
    {
        LegoBuilder[] construcoes = FindObjectsByType<LegoBuilder>(FindObjectsSortMode.None);
        Vector2 minhaPosPlana = new Vector2(transform.position.x, transform.position.z);

        foreach (LegoBuilder lb in construcoes)
        {
            if (lb == null || !lb.gameObject.activeInHierarchy || lb.estaConstruido) continue;

            if (identidade != null && lb.quemPodeConstruir != PersonagemID.QualquerUm && lb.quemPodeConstruir != identidade.idDoPersonagem)
            {
                continue;
            }

            Vector3 centroPilha = lb.transform.position + lb.deslocamentoDaPilha;
            Vector2 centroPlano = new Vector2(centroPilha.x, centroPilha.z);

            if (Vector2.Distance(minhaPosPlana, centroPlano) <= lb.raioParaConstruir + 0.5f)
            {
                return true;
            }
        }

        return false;
    }

    private bool BotaoBolinhaFoiApertadoNesteFrame()
    {
        if (controleTentaculos != null && controleTentaculos.action != null)
        {
            return controleTentaculos.action.WasPressedThisFrame();
        }
        if (Gamepad.current != null && Gamepad.current.buttonEast.wasPressedThisFrame)
        {
            return true;
        }
        return false;
    }

    private bool BotaoBolinhaEstaSegurado()
    {
        if (controleTentaculos != null && controleTentaculos.action != null)
        {
            return controleTentaculos.action.IsPressed();
        }
        if (Gamepad.current != null && Gamepad.current.buttonEast.isPressed)
        {
            return true;
        }
        return false;
    }

    private bool PodeIniciarHabilidade()
    {
        if (!GameplayLockManager.EstaLiberado(MecanicaJogo.Combate))
        {
            return false;
        }
        if (GameplayLockManager.Instance != null && GameplayLockManager.Instance.EmCutscene)
        {
            return false;
        }
        if (scriptMovimento != null)
        {
            if (!scriptMovimento.isGrounded || scriptMovimento.isGliding || scriptMovimento.isEarthSlamming)
                return false;
        }
        if (scriptCombate != null && scriptCombate.isAttacking)
        {
            return false;
        }
        return true;
    }

    private void AtivarTravaTotalPersonagem()
    {
        if (!travaTotalAtiva)
        {
            travaTotalAtiva = true;
            posicaoTravadaMundo = transform.position;
            rotacaoTravadaMundo = transform.rotation;

            if (scriptMovimento != null)
            {
                movimentoEstavaAtivoAntes = scriptMovimento.enabled;
                scriptMovimento.isAttacking = true;
                scriptMovimento.currentSpeed = 0f;
                if (desativarScriptsDeMovimentoECombate)
                {
                    scriptMovimento.enabled = false;
                }
            }

            if (scriptCombate != null)
            {
                combateEstavaAtivoAntes = scriptCombate.enabled;
                scriptCombate.isAttacking = true;
                if (desativarScriptsDeMovimentoECombate)
                {
                    scriptCombate.enabled = false;
                }
            }

            if (anim != null && desativarRootMotionNaHabilidade)
            {
                rootMotionEstavaAtivoAntes = anim.applyRootMotion;
                anim.applyRootMotion = false;
            }

            if (travarNoGameplayLockManager && GameplayLockManager.Instance != null)
            {
                lockMovimentoEstavaLiberadoAntes = GameplayLockManager.Instance.ConsultarMecanica(MecanicaJogo.Movimento);
                lockPuloEstavaLiberadoAntes = GameplayLockManager.Instance.ConsultarMecanica(MecanicaJogo.Pulo);
                lockTrocaEstavaLiberadoAntes = GameplayLockManager.Instance.ConsultarMecanica(MecanicaJogo.TrocaPersonagem);

                GameplayLockManager.Instance.TravarMecanica(MecanicaJogo.Movimento);
                GameplayLockManager.Instance.TravarMecanica(MecanicaJogo.Pulo);

                if (travarTrocaDePersonagem)
                {
                    GameplayLockManager.Instance.TravarMecanica(MecanicaJogo.TrocaPersonagem);
                }
            }
        }

        ManterPersonagemTravadoNoLugar();
    }

    private void ManterPersonagemTravadoNoLugar()
    {
        if (scriptMovimento != null)
        {
            scriptMovimento.isAttacking = true;
            scriptMovimento.currentSpeed = 0f;
            if (desativarScriptsDeMovimentoECombate && scriptMovimento.enabled)
            {
                scriptMovimento.enabled = false;
            }
        }

        if (scriptCombate != null)
        {
            scriptCombate.isAttacking = true;
            if (desativarScriptsDeMovimentoECombate && scriptCombate.enabled)
            {
                scriptCombate.enabled = false;
            }
        }

        if (rb != null)
        {
            if (!rb.isKinematic)
            {
                rb.linearVelocity = new Vector3(0f, rb.linearVelocity.y, 0f);
                rb.angularVelocity = Vector3.zero;
            }

            if (travarPosicaoHorizontalXZ)
            {
                Vector3 posFixada = new Vector3(posicaoTravadaMundo.x, rb.position.y, posicaoTravadaMundo.z);
                rb.position = posFixada;
                rb.rotation = rotacaoTravadaMundo;
            }
        }
        else if (travarPosicaoHorizontalXZ)
        {
            transform.position = new Vector3(posicaoTravadaMundo.x, transform.position.y, posicaoTravadaMundo.z);
            transform.rotation = rotacaoTravadaMundo;
        }
    }

    private void RestaurarControlePersonagem()
    {
        if (!travaTotalAtiva) return;

        travaTotalAtiva = false;

        if (scriptMovimento != null)
        {
            scriptMovimento.isAttacking = false;
            scriptMovimento.currentSpeed = 0f;
            if (desativarScriptsDeMovimentoECombate && movimentoEstavaAtivoAntes)
            {
                scriptMovimento.enabled = true;
            }
        }

        if (scriptCombate != null)
        {
            scriptCombate.isAttacking = false;
            if (desativarScriptsDeMovimentoECombate && combateEstavaAtivoAntes)
            {
                scriptCombate.enabled = true;
            }
        }

        if (anim != null && desativarRootMotionNaHabilidade)
        {
            anim.applyRootMotion = rootMotionEstavaAtivoAntes;
        }

        if (travarNoGameplayLockManager && GameplayLockManager.Instance != null)
        {
            if (lockMovimentoEstavaLiberadoAntes)
            {
                GameplayLockManager.Instance.LiberarMecanica(MecanicaJogo.Movimento);
            }
            if (lockPuloEstavaLiberadoAntes)
            {
                GameplayLockManager.Instance.LiberarMecanica(MecanicaJogo.Pulo);
            }
            if (travarTrocaDePersonagem && lockTrocaEstavaLiberadoAntes)
            {
                GameplayLockManager.Instance.LiberarMecanica(MecanicaJogo.TrocaPersonagem);
            }
        }
    }

    private void IniciarCarregamento()
    {
        faseAtual = FaseHabilidade.SegurandoParaCriar;
        timerFaseAtual = 0f;
        timerSeguranca = 0f;
        AtivarTravaTotalPersonagem();

        if (anim != null)
        {
            if (!string.IsNullOrEmpty(triggerConfirmouTentaculos)) anim.ResetTrigger(triggerConfirmouTentaculos);
            if (!string.IsNullOrEmpty(triggerDescerBater)) anim.ResetTrigger(triggerDescerBater);

            if (!string.IsNullOrEmpty(nomeEstadoPrimeiraAnim))
            {
                anim.CrossFadeInFixedTime(nomeEstadoPrimeiraAnim, 0.08f, 0);
            }
            else if (!string.IsNullOrEmpty(triggerIniciarCarregamento))
            {
                anim.SetTrigger(triggerIniciarCarregamento);
            }
            else if (!string.IsNullOrEmpty(boolCarregando))
            {
                anim.SetBool(boolCarregando, true);
            }
        }

        if (arcoCarregamento3D != null)
{
    arcoCarregamento3D.IniciarCarregamento(transform);
}
    }

    public void AnimEvent_ConfirmarTentaculos()
    {
        if (faseAtual != FaseHabilidade.SegurandoParaCriar && faseAtual != FaseHabilidade.Inativa) return;

    tempoMedidoAteConfirmar = timerFaseAtual;
        faseAtual = FaseHabilidade.TentaculosOndulando;
        timerFaseAtual = 0f;
        timerSeguranca = 0f;
        afastarCamera = true;
        AtivarTravaTotalPersonagem();

        if (anim != null)
        {
            if (!string.IsNullOrEmpty(boolCarregando)) anim.SetBool(boolCarregando, false);
            if (!string.IsNullOrEmpty(triggerConfirmouTentaculos)) anim.SetTrigger(triggerConfirmouTentaculos);
        }

        CriarGeometriaPocaETentaculos();
        if (arcoCarregamento3D != null)
{
    arcoCarregamento3D.ConcluirCarregamento();
}
    }

    public void AnimEvent_TentaculosAgarrar()
    {
        if (faseAtual == FaseHabilidade.Inativa) return;
        AtivarTravaTotalPersonagem();
        if (listaTentaculos.Count == 0) CriarGeometriaPocaETentaculos();

        faseAtual = FaseHabilidade.IndoAgarrar;
        timerFaseAtual = 0f;

        DistribuirInimigosPelosTentaculos();
    }

    public void AnimEvent_TentaculosSubir()
    {
        if (faseAtual == FaseHabilidade.Inativa) return;
        AtivarTravaTotalPersonagem();
        if (listaTentaculos.Count == 0) CriarGeometriaPocaETentaculos();

        faseAtual = FaseHabilidade.SubindoInimigos;
        timerFaseAtual = 0f;

        Vector3 posChao = ObterPosicaoChao() + Vector3.up * offsetAlturaBaseChao;

        for (int i = 0; i < listaTentaculos.Count; i++)
        {
            DadosTentaculoUnico t = listaTentaculos[i];
            t.posPontaInicioFase = t.posPontaAtual;
            t.progressoFase = 0f;

            Vector3 dirAtual = t.posPontaAtual - posChao;
            dirAtual.y = 0f;
            if (dirAtual.sqrMagnitude < 0.01f)
            {
                dirAtual = ObterDirecaoDoTentaculo(t, posChao);
            }
            else
            {
                dirAtual.Normalize();
            }

            float distHorizontalSubida = distanciaSaidaNaBase + Mathf.Max(1.0f, aberturaAoSubir);
            t.posPontaAlvo = posChao + (dirAtual * distHorizontalSubida) + (Vector3.up * alturaExtraAoSubir);
        }
    }

    public void AnimEvent_TentaculosBater()
    {
        if (faseAtual == FaseHabilidade.Inativa || faseAtual == FaseHabilidade.BatendoNoChao) return;
        AtivarTravaTotalPersonagem();

        faseAtual = FaseHabilidade.BatendoNoChao;
        timerFaseAtual = 0f;

        if (anim != null && !string.IsNullOrEmpty(triggerDescerBater))
        {
            anim.SetTrigger(triggerDescerBater);
        }

        Vector3 posChaoBase = ObterPosicaoChao() + Vector3.up * offsetAlturaBaseChao;

        for (int i = 0; i < listaTentaculos.Count; i++)
        {
            DadosTentaculoUnico t = listaTentaculos[i];
            t.jaBateuNoChao = false;
            t.posPontaInicioFase = t.posPontaAtual;
            t.progressoFase = 0f;

            Vector3 dirGolpe = t.posPontaAtual - posChaoBase;
            dirGolpe.y = 0f;
            if (dirGolpe.sqrMagnitude < 0.01f)
            {
                dirGolpe = ObterDirecaoDoTentaculo(t, posChaoBase);
            }
            else
            {
                dirGolpe.Normalize();
            }

            float alcanceTotalDoGolpe = distanciaSaidaNaBase + Mathf.Max(2.0f, distanciaBaterNoChao);
            Vector3 pontoBatida = posChaoBase + (dirGolpe * alcanceTotalDoGolpe);
            pontoBatida.y = ObterAlturaSeguraAcimaDoChao(pontoBatida, grossuraPontaTentaculo * 0.5f);

            t.posPontaAlvo = pontoBatida;
        }
    }

    public void AnimEvent_FimTentaculos()
    {
        FinalizarOuCancelarTudo(false);
    }

    private float ObterAlturaSeguraAcimaDoChao(Vector3 posXZ, float raioTuboNoPonto)
    {
        float yBasePadrao = ObterPosicaoChao().y + offsetAlturaBaseChao;
        LayerMask maskChao = (scriptMovimento != null && scriptMovimento.groundLayer.value != 0) ? scriptMovimento.groundLayer : ~0;

        Vector3 origemRay = new Vector3(posXZ.x, yBasePadrao + 12.0f, posXZ.z);
        if (Physics.Raycast(origemRay, Vector3.down, out RaycastHit hit, 25.0f, maskChao, QueryTriggerInteraction.Ignore))
        {
            if (hit.transform != transform && !hit.transform.IsChildOf(transform))
            {
                yBasePadrao = Mathf.Max(yBasePadrao, hit.point.y);
            }
        }

        return yBasePadrao + raioTuboNoPonto + alturaMinimaBaterNoChao;
    }

    private void CriarBaseDeAguaNoChao(Vector3 posChao)
    {
        Vector3 posCentroBase = posChao + Vector3.up * ((alturaBaseY * 0.5f) + offsetAlturaBaseChao);

        if (objetoBaseAguaProprio != null)
        {
            if (baseEhObjetoDaCena)
            {
                objetoBaseAguaProprio.SetActive(true);
                containerBaseAtiva = objetoBaseAguaProprio.transform;
                containerBaseAtiva.position = posCentroBase;
                containerBaseAtiva.localScale = Vector3.zero;
                return;
            }
            else
            {
                GameObject pivoBase = new GameObject("ContainerBaseAgua_Katara");
                pivoBase.transform.position = posCentroBase;
                pivoBase.transform.rotation = Quaternion.identity;
                pivoBase.transform.localScale = Vector3.zero;

                GameObject instancia = Instantiate(objetoBaseAguaProprio, pivoBase.transform);
                instancia.SetActive(true);

                Renderer rend = instancia.GetComponentInChildren<Renderer>();
                if (rend != null)
                {
                    instancia.transform.localPosition = Vector3.zero;
                    Vector3 tamAtual = rend.bounds.size;
                    float compX = tamAtual.x > 0.001f ? (1f / tamAtual.x) : 1f;
                    float compY = tamAtual.y > 0.001f ? (1f / tamAtual.y) : 1f;
                    float compZ = tamAtual.z > 0.001f ? (1f / tamAtual.z) : 1f;

                    instancia.transform.localScale = new Vector3(
                        instancia.transform.localScale.x * compX,
                        instancia.transform.localScale.y * compY,
                        instancia.transform.localScale.z * compZ
                    );

                    Vector3 diffCentro = pivoBase.transform.position - rend.bounds.center;
                    instancia.transform.position += diffCentro;
                }

                containerBaseAtiva = pivoBase.transform;
                return;
            }
        }

        GameObject cilindroPadrao = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        cilindroPadrao.name = "PocaAgua_Katara";
        Collider colCilindro = cilindroPadrao.GetComponent<Collider>();
        if (colCilindro != null) Destroy(colCilindro);

        if (materiaisAgua != null && materiaisAgua.Length > 0)
        {
            MeshRenderer mr = cilindroPadrao.GetComponent<MeshRenderer>();
            mr.sharedMaterials = materiaisAgua;
            mr.shadowCastingMode = modoSombraAgua;
        }

        cilindroPadrao.transform.position = posCentroBase;
        cilindroPadrao.transform.localScale = Vector3.zero;
        containerBaseAtiva = cilindroPadrao.transform;
    }

    private void CriarGeometriaPocaETentaculos()
    {
        LimparObjetosDeAgua();

        if (materiaisAgua == null || materiaisAgua.Length == 0) ExtrairMaterialAgua();

        Vector3 posChao = ObterPosicaoChao();

        if (vfxSplashChao != null)
        {
            Instantiate(vfxSplashChao, posChao, Quaternion.identity);
        }

        CriarBaseDeAguaNoChao(posChao);

        bool temPontosVazios = pontosAlvoDosTentaculos != null && pontosAlvoDosTentaculos.Length > 0;
        int total = temPontosVazios ? pontosAlvoDosTentaculos.Length : 5;

        for (int i = 0; i < total; i++)
        {
            DadosTentaculoUnico dados = new DadosTentaculoUnico();
            float fracao = total > 1 ? (float)i / (total - 1) : 0.5f;
            dados.anguloBaseGraus = Mathf.Lerp(-110f, 110f, fracao);
            dados.sementeAleatoria = i * 1.65f + Random.Range(0f, 1.5f);

            if (temPontosVazios && pontosAlvoDosTentaculos[i] != null)
            {
                dados.pontoVazioRef = pontosAlvoDosTentaculos[i];
            }

            Vector3 dirRadial = ObterDirecaoDoTentaculo(dados, posChao);
            dados.posBaseMundo = posChao + dirRadial * distanciaSaidaNaBase + Vector3.up * (alturaBaseY * 0.5f + offsetAlturaBaseChao);
            dados.posPontaAtual = dados.posBaseMundo;
            dados.posPontaAlvo = dados.pontoVazioRef != null ? dados.pontoVazioRef.position : (dados.posBaseMundo + dirRadial * 5f + Vector3.up * 6f);
            dados.posPontaInicioFase = dados.posBaseMundo;
            dados.p1Atual = dados.posBaseMundo;
            dados.p2Atual = dados.posBaseMundo;

            CriarMalhaUnicaDoTentaculo(dados, i);
            listaTentaculos.Add(dados);
        }
    }

    private void CriarMalhaUnicaDoTentaculo(DadosTentaculoUnico dados, int indice)
    {
        GameObject obj = new GameObject("TentaculoUnico_" + indice);
        obj.transform.position = Vector3.zero;
        obj.transform.rotation = Quaternion.identity;
        obj.transform.localScale = Vector3.one;

        MeshFilter mf = obj.AddComponent<MeshFilter>();
        MeshRenderer mr = obj.AddComponent<MeshRenderer>();

        if (materiaisAgua != null && materiaisAgua.Length > 0)
        {
            mr.sharedMaterials = materiaisAgua;
            mr.shadowCastingMode = modoSombraAgua;
        }

        Mesh malha = new Mesh();
        malha.name = "MalhaTentaculo_" + indice;
        malha.MarkDynamic();

        int vertsPorAnel = LADOS_CILINDRO + 1;
        int totalVerts = (ANEIS_MALHA_UNICA + 1) * vertsPorAnel + 1;
        dados.verticesAtuais = new Vector3[totalVerts];
        Vector2[] uvs = new Vector2[totalVerts];

        for (int a = 0; a <= ANEIS_MALHA_UNICA; a++)
        {
            float v = (float)a / ANEIS_MALHA_UNICA;
            for (int l = 0; l <= LADOS_CILINDRO; l++)
            {
                float u = (float)l / LADOS_CILINDRO;
                int idx = a * vertsPorAnel + l;
                uvs[idx] = new Vector2(u, v);
            }
        }
        uvs[totalVerts - 1] = new Vector2(0.5f, 1f);

        List<int> tris = new List<int>();
        for (int a = 0; a < ANEIS_MALHA_UNICA; a++)
        {
            for (int l = 0; l < LADOS_CILINDRO; l++)
            {
                int atual = a * vertsPorAnel + l;
                int proxAnel = (a + 1) * vertsPorAnel + l;

                tris.Add(atual);
                tris.Add(proxAnel);
                tris.Add(atual + 1);

                tris.Add(atual + 1);
                tris.Add(proxAnel);
                tris.Add(proxAnel + 1);
            }
        }

        int idxPontaFinal = totalVerts - 1;
        int ultimoAnelInicio = ANEIS_MALHA_UNICA * vertsPorAnel;
        for (int l = 0; l < LADOS_CILINDRO; l++)
        {
            tris.Add(ultimoAnelInicio + l);
            tris.Add(idxPontaFinal);
            tris.Add(ultimoAnelInicio + l + 1);
        }

        malha.vertices = dados.verticesAtuais;
        malha.uv = uvs;
        malha.triangles = tris.ToArray();

        mf.mesh = malha;
        dados.malhaDeformavel = malha;
        dados.objetoTentaculo = obj.transform;
    }

    private void AtualizarPocaETentaculos()
    {
        timerFaseAtual += Time.deltaTime;
        Vector3 posChao = ObterPosicaoChao();
        Vector3 posBaseReferencia = posChao + Vector3.up * offsetAlturaBaseChao;

        if (containerBaseAtiva != null)
        {
            float pulsoPoca = 1f + Mathf.Sin(Time.time * 5f) * 0.04f;
            Vector3 posCentroBase = posBaseReferencia + Vector3.up * (alturaBaseY * 0.5f);
            Vector3 escalaAlvoPoca = new Vector3(tamanhoBaseX_Z * pulsoPoca, alturaBaseY, tamanhoBaseX_Z * pulsoPoca);

            containerBaseAtiva.position = posCentroBase;
            containerBaseAtiva.localScale = Vector3.Lerp(containerBaseAtiva.localScale, escalaAlvoPoca, 10f * Time.deltaTime);
        }

        float tempoTotalSubida = Mathf.Max(0.1f, duracaoDaSubida) + Mathf.Max(0f, tempoSegurandoNoTopo);
        if (faseAtual == FaseHabilidade.SubindoInimigos && descerAutomaticoAposSubir && timerFaseAtual >= tempoTotalSubida)
        {
            AnimEvent_TentaculosBater();
        }

        bool todosBateram = true;

        for (int i = 0; i < listaTentaculos.Count; i++)
        {
            DadosTentaculoUnico t = listaTentaculos[i];
            Vector3 dirRadial = ObterDirecaoDoTentaculo(t, posBaseReferencia);
            t.posBaseMundo = posBaseReferencia + dirRadial * distanciaSaidaNaBase + Vector3.up * (alturaBaseY * 0.5f);

            Vector3 p1Alvo;
            Vector3 p2Alvo;

            if (faseAtual == FaseHabilidade.TentaculosOndulando)
            {
                Vector3 centroAlvo = t.pontoVazioRef != null ? t.pontoVazioRef.position : (posBaseReferencia + dirRadial * 5f + Vector3.up * 6f);
                float ondaX = Mathf.Sin(Time.time * velocidadeOndulacao + t.sementeAleatoria) * amplitudeOndulacao;
                float ondaY = Mathf.Cos(Time.time * (velocidadeOndulacao * 0.8f) + t.sementeAleatoria) * (amplitudeOndulacao * 0.6f);
                Vector3 lateral = Vector3.Cross(Vector3.up, dirRadial).normalized;

                t.posPontaAlvo = centroAlvo + (lateral * ondaX) + (Vector3.up * ondaY);
                t.posPontaAtual = Vector3.Lerp(t.posPontaAtual, t.posPontaAlvo, 7f * Time.deltaTime);

                CalcularPontosControleCurvaIdle(t.posBaseMundo, t.posPontaAtual, dirRadial, out p1Alvo, out p2Alvo);
                t.p1Atual = Vector3.Lerp(t.p1Atual, p1Alvo, 12f * Time.deltaTime);
                t.p2Atual = Vector3.Lerp(t.p2Atual, p2Alvo, 12f * Time.deltaTime);
            }
            else if (faseAtual == FaseHabilidade.IndoAgarrar)
            {
                if (t.inimigoPreso != null && t.inimigoPreso.gameObject.activeInHierarchy)
                {
                    t.posPontaAlvo = new Vector3(
                        t.inimigoPreso.transform.position.x,
                        posBaseReferencia.y + alturaRenteAoChaoNoAgarrao,
                        t.inimigoPreso.transform.position.z
                    );
                }

                t.posPontaAtual = Vector3.MoveTowards(t.posPontaAtual, t.posPontaAlvo, velocidadeEsticarAgarrao * Time.deltaTime);

                Vector3 pontoRaso1 = Vector3.Lerp(t.posBaseMundo, t.posPontaAtual, 0.35f);
                Vector3 pontoRaso2 = Vector3.Lerp(t.posBaseMundo, t.posPontaAtual, 0.70f);
                pontoRaso1.y = Mathf.Lerp(t.posBaseMundo.y, posBaseReferencia.y + alturaRenteAoChaoNoAgarrao, 0.7f);
                pontoRaso2.y = posBaseReferencia.y + alturaRenteAoChaoNoAgarrao;

                t.p1Atual = Vector3.Lerp(t.p1Atual, pontoRaso1, 20f * Time.deltaTime);
                t.p2Atual = Vector3.Lerp(t.p2Atual, pontoRaso2, 20f * Time.deltaTime);

                if (t.inimigoPreso != null && Vector3.Distance(t.posPontaAtual, t.posPontaAlvo) < 2.5f)
                {
                    ManterInimigoNaPonta(t);
                }
            }
            else if (faseAtual == FaseHabilidade.SubindoInimigos)
            {
                float durSubida = Mathf.Max(0.08f, duracaoDaSubida);
                t.progressoFase = Mathf.Clamp01(timerFaseAtual / durSubida);
                float tSuave = Mathf.SmoothStep(0f, 1f, t.progressoFase);

                Vector3 posHorizontal = Vector3.Lerp(t.posPontaInicioFase, t.posPontaAlvo, tSuave);
                float curvaVertical = Mathf.Sin(t.progressoFase * Mathf.PI * 0.5f);
                posHorizontal.y = Mathf.Lerp(t.posPontaInicioFase.y, t.posPontaAlvo.y, curvaVertical);

                t.posPontaAtual = posHorizontal;
                ManterInimigoNaPonta(t);

                Vector3 dirParaPonta = t.posPontaAtual - t.posBaseMundo;
                dirParaPonta.y = 0f;
                Vector3 dirSubida = dirParaPonta.sqrMagnitude > 0.01f ? dirParaPonta.normalized : dirRadial;

                float elevacaoCurva = Mathf.Max(3.0f, alturaExtraAoSubir * 0.35f);
                p1Alvo = Vector3.Lerp(t.posBaseMundo, t.posPontaAtual, 0.35f) + (dirSubida * (aberturaAoSubir * 0.15f)) + (Vector3.up * (elevacaoCurva * 0.7f));
                p2Alvo = Vector3.Lerp(t.posBaseMundo, t.posPontaAtual, 0.70f) + (Vector3.up * elevacaoCurva);

                t.p1Atual = Vector3.Lerp(t.p1Atual, p1Alvo, 18f * Time.deltaTime);
                t.p2Atual = Vector3.Lerp(t.p2Atual, p2Alvo, 18f * Time.deltaTime);
            }
            else if (faseAtual == FaseHabilidade.BatendoNoChao)
            {
                float duracao = Mathf.Max(0.08f, duracaoChicotadaDescida);
                t.progressoFase = Mathf.Clamp01(t.progressoFase + (Time.deltaTime / duracao));

                float progBase1 = Mathf.Clamp01(t.progressoFase * 2.4f);
                float progMeio2 = Mathf.Clamp01((t.progressoFase - 0.15f) * 2.0f);
                float progPonta = Mathf.Clamp01((t.progressoFase - 0.32f) / 0.68f);
                float progPontaAcelerado = progPonta * progPonta;

                float raioTerco1 = Mathf.Lerp(grossuraBaseTentaculo * 0.5f, grossuraPontaTentaculo * 0.5f, 0.35f);
                float raioTerco2 = Mathf.Lerp(grossuraBaseTentaculo * 0.5f, grossuraPontaTentaculo * 0.5f, 0.70f);

                Vector3 p1Chao = Vector3.Lerp(t.posBaseMundo, t.posPontaAlvo, 0.35f);
                p1Chao.y = ObterAlturaSeguraAcimaDoChao(p1Chao, raioTerco1);

                Vector3 p2Chao = Vector3.Lerp(t.posBaseMundo, t.posPontaAlvo, 0.70f);
                p2Chao.y = ObterAlturaSeguraAcimaDoChao(p2Chao, raioTerco2);

                float elevacaoTopo = Mathf.Max(3.0f, alturaExtraAoSubir * 0.35f);
                Vector3 p1Alto = Vector3.Lerp(t.posBaseMundo, t.posPontaInicioFase, 0.35f) + Vector3.up * (elevacaoTopo * 0.7f);
                Vector3 p2Alto = Vector3.Lerp(t.posBaseMundo, t.posPontaInicioFase, 0.70f) + Vector3.up * elevacaoTopo;

                t.p1Atual = Vector3.Lerp(p1Alto, p1Chao, progBase1);
                t.p2Atual = Vector3.Lerp(p2Alto, p2Chao, progMeio2);

                Vector3 posHorizontalSlam = Vector3.Lerp(t.posPontaInicioFase, t.posPontaAlvo, Mathf.SmoothStep(0f, 1f, t.progressoFase));
                posHorizontalSlam.y = Mathf.Lerp(t.posPontaInicioFase.y, t.posPontaAlvo.y, progPontaAcelerado);
                t.posPontaAtual = posHorizontalSlam;

                ManterInimigoNaPonta(t);

                if (!t.jaBateuNoChao)
                {
                    if (t.progressoFase >= 0.98f || Vector3.Distance(t.posPontaAtual, t.posPontaAlvo) <= 0.6f)
                    {
                        t.jaBateuNoChao = true;
                        t.posPontaAtual = t.posPontaAlvo;
                        ExecutarImpactoSlamDoTentaculo(t);
                    }
                    else
                    {
                        todosBateram = false;
                    }
                }
            }

            DistorcerMalhaUnicaDoTentaculo(t, dirRadial);
        }

        if (faseAtual == FaseHabilidade.BatendoNoChao && todosBateram && timerFaseAtual > (duracaoChicotadaDescida + 0.35f))
        {
            FinalizarOuCancelarTudo(false);
        }
    }

    private void CalcularPontosControleCurvaIdle(Vector3 p0, Vector3 p3, Vector3 dirRadial, out Vector3 p1, out Vector3 p2)
    {
        float tBarriga = Mathf.Clamp(alturaDaBarrigaNaCurva, 0.1f, 0.9f);
        Vector3 pontoNaReta1 = Vector3.Lerp(p0, p3, tBarriga * 0.55f);
        Vector3 pontoNaReta2 = Vector3.Lerp(p0, p3, Mathf.Min(0.95f, tBarriga + 0.2f));

        p1 = pontoNaReta1 + (dirRadial * forcaBarrigaLateral) + (Vector3.up * elevacaoExtraBarriga);
        p2 = pontoNaReta2 - (dirRadial * (forcaBarrigaLateral * curvaturaEmS * 0.5f)) + (Vector3.up * (elevacaoExtraBarriga * 0.5f));
    }

    private void DistorcerMalhaUnicaDoTentaculo(DadosTentaculoUnico t, Vector3 dirRadial)
    {
        if (t.malhaDeformavel == null || t.verticesAtuais == null) return;

        Vector3 p0 = t.posBaseMundo;
        Vector3 p1 = t.p1Atual;
        Vector3 p2 = t.p2Atual;
        Vector3 p3 = t.posPontaAtual;

        int vertsPorAnel = LADOS_CILINDRO + 1;
        float pisoMinimoGeral = ObterPosicaoChao().y + offsetAlturaBaseChao;

        for (int a = 0; a <= ANEIS_MALHA_UNICA; a++)
        {
            float frac = (float)a / ANEIS_MALHA_UNICA;
            Vector3 centroAnel = CalcularBezierCubica(frac, p0, p1, p2, p3);
            Vector3 tangente = CalcularTangenteBezierCubica(frac, p0, p1, p2, p3);

            if (tangente.sqrMagnitude < 0.0001f) tangente = Vector3.up;
            else tangente.Normalize();

            Quaternion rotAnel = Quaternion.LookRotation(tangente, dirRadial);
            float raioAtual = Mathf.Lerp(grossuraBaseTentaculo * 0.5f, grossuraPontaTentaculo * 0.5f, Mathf.Pow(frac, 0.85f));

            float alturaMinimaCentro = pisoMinimoGeral + raioAtual + 0.05f;
            if (centroAnel.y < alturaMinimaCentro)
            {
                centroAnel.y = alturaMinimaCentro;
            }

            for (int l = 0; l <= LADOS_CILINDRO; l++)
            {
                float ang = ((float)l / LADOS_CILINDRO) * Mathf.PI * 2f;
                Vector3 dirLocal = new Vector3(Mathf.Cos(ang) * raioAtual, Mathf.Sin(ang) * raioAtual, 0f);
                int idx = a * vertsPorAnel + l;
                Vector3 vertMundo = centroAnel + (rotAnel * dirLocal);

                if (vertMundo.y < pisoMinimoGeral + 0.03f)
                {
                    vertMundo.y = pisoMinimoGeral + 0.03f;
                }

                t.verticesAtuais[idx] = vertMundo;
            }
        }

        Vector3 pontaFinal = p3;
        if (pontaFinal.y < pisoMinimoGeral + (grossuraPontaTentaculo * 0.5f))
        {
            pontaFinal.y = pisoMinimoGeral + (grossuraPontaTentaculo * 0.5f);
        }
        t.verticesAtuais[t.verticesAtuais.Length - 1] = pontaFinal;

        t.malhaDeformavel.vertices = t.verticesAtuais;
        t.malhaDeformavel.RecalculateNormals();
        t.malhaDeformavel.RecalculateBounds();
    }

    private Vector3 ObterDirecaoDoTentaculo(DadosTentaculoUnico t, Vector3 posChao)
    {
        if (t.pontoVazioRef != null)
        {
            Vector3 dir = t.pontoVazioRef.position - posChao;
            dir.y = 0f;
            if (dir.sqrMagnitude > 0.01f) return dir.normalized;
        }
        return ObterDirecaoRadialTentaculo(t.anguloBaseGraus);
    }

    private void DistribuirInimigosPelosTentaculos()
    {
        UniversalEnemy[] todosInimigos = FindObjectsByType<UniversalEnemy>(FindObjectsSortMode.None);
        HashSet<UniversalEnemy> inimigosJaEscolhidos = new HashSet<UniversalEnemy>();
        Vector3 posBaseReferencia = ObterPosicaoChao() + Vector3.up * offsetAlturaBaseChao;

        for (int i = 0; i < listaTentaculos.Count; i++)
        {
            DadosTentaculoUnico t = listaTentaculos[i];
            t.posPontaInicioFase = t.posPontaAtual;
            t.progressoFase = 0f;

            UniversalEnemy melhorInimigo = null;
            float menorDist = Mathf.Infinity;

            foreach (UniversalEnemy inimigo in todosInimigos)
            {
                if (inimigo == null || !inimigo.gameObject.activeInHierarchy) continue;
                if (inimigo.currentState == UniversalEnemy.EnemyState.Dead) continue;
                if (inimigosJaEscolhidos.Contains(inimigo)) continue;

                float distDaKatara = Vector3.Distance(transform.position, inimigo.transform.position);
                if (distDaKatara > raioBuscaInimigos) continue;

                float distDaPonta = Vector3.Distance(t.posBaseMundo, inimigo.transform.position);
                if (distDaPonta < menorDist)
                {
                    menorDist = distDaPonta;
                    melhorInimigo = inimigo;
                }
            }

            if (melhorInimigo != null)
            {
                inimigosJaEscolhidos.Add(melhorInimigo);
                PrenderInimigoNoTentaculo(t, melhorInimigo, posBaseReferencia);
            }
            else
            {
                Vector3 dirRadial = ObterDirecaoDoTentaculo(t, posBaseReferencia);
                float alcanceEsticar = distanciaSaidaNaBase + Mathf.Max(2.0f, distanciaEsticarAgarraoVazio);
                t.posPontaAlvo = posBaseReferencia + (dirRadial * alcanceEsticar) + (Vector3.up * alturaRenteAoChaoNoAgarrao);
            }
        }
    }

    private void PrenderInimigoNoTentaculo(DadosTentaculoUnico t, UniversalEnemy inimigo, Vector3 posBaseReferencia)
    {
        t.inimigoPreso = inimigo;
        t.agentInimigoPreso = inimigo.GetComponent<NavMeshAgent>();

        inimigo.currentState = UniversalEnemy.EnemyState.Stunned;
        if (inimigo.hitboxAtaque != null) inimigo.hitboxAtaque.SetActive(false);

        if (t.agentInimigoPreso != null && t.agentInimigoPreso.enabled)
        {
            if (t.agentInimigoPreso.isOnNavMesh)
            {
                t.agentInimigoPreso.isStopped = true;
                t.agentInimigoPreso.velocity = Vector3.zero;
            }
            t.agentInimigoPreso.enabled = false;
        }

        t.posPontaAlvo = new Vector3(
            inimigo.transform.position.x,
            posBaseReferencia.y + alturaRenteAoChaoNoAgarrao,
            inimigo.transform.position.z
        );
    }

    private void ManterInimigoNaPonta(DadosTentaculoUnico t)
    {
        if (t.inimigoPreso == null || !t.inimigoPreso.gameObject.activeInHierarchy) return;
        if (t.inimigoPreso.currentState == UniversalEnemy.EnemyState.Dead) return;

        float pisoMinimo = ObterPosicaoChao().y + offsetAlturaBaseChao;
        Vector3 posInimigo = t.posPontaAtual - Vector3.up * 0.6f;
        if (posInimigo.y < pisoMinimo) posInimigo.y = pisoMinimo;
        t.inimigoPreso.transform.position = posInimigo;
    }

    private void ExecutarImpactoSlamDoTentaculo(DadosTentaculoUnico t)
    {
        Vector3 pontoImpacto = t.posPontaAlvo;

        if (vfxExplosaoImpacto != null)
        {
            Instantiate(vfxExplosaoImpacto, pontoImpacto, Quaternion.identity);
        }
        else if (vfxSplashChao != null)
        {
            Instantiate(vfxSplashChao, pontoImpacto, Quaternion.identity);
        }

        HashSet<UniversalEnemy> atingidosNoPonto = new HashSet<UniversalEnemy>();

        if (t.inimigoPreso != null && t.inimigoPreso.gameObject.activeInHierarchy)
        {
            SoltarInimigoPresoNoChao(t, pontoImpacto);
            atingidosNoPonto.Add(t.inimigoPreso);
            t.inimigoPreso.ReceberDano(danoDoSlam, knockbackDoSlam, transform);
            t.inimigoPreso = null;
        }

        Collider[] extras = Physics.OverlapSphere(pontoImpacto, raioDanoExtraNoChao);
        foreach (Collider col in extras)
        {
            UniversalEnemy inimigoExtra = col.GetComponentInParent<UniversalEnemy>();
            if (inimigoExtra != null && inimigoExtra.currentState != UniversalEnemy.EnemyState.Dead && !atingidosNoPonto.Contains(inimigoExtra))
            {
                atingidosNoPonto.Add(inimigoExtra);
                inimigoExtra.ReceberDano(danoDoSlam * 0.75f, knockbackDoSlam, transform);
            }
        }
    }

    private void SoltarInimigoPresoNoChao(DadosTentaculoUnico t, Vector3 posicaoChao)
    {
        if (t.inimigoPreso == null) return;

        Vector3 posSegura = posicaoChao;
        if (NavMesh.SamplePosition(posicaoChao, out NavMeshHit hitNav, 6.0f, NavMesh.AllAreas))
        {
            posSegura = hitNav.position;
        }

        t.inimigoPreso.transform.position = posSegura;

        if (t.agentInimigoPreso != null)
        {
            t.agentInimigoPreso.enabled = true;
            if (t.agentInimigoPreso.isOnNavMesh)
            {
                t.agentInimigoPreso.Warp(posSegura);
            }
        }
    }

    private void AtualizarPosicaoCamera()
    {
        if (pontoDeCamera == null) return;

        if (!cameraGuardada)
        {
            posOriginalCameraLocal = pontoDeCamera.localPosition;
            cameraGuardada = true;
        }

        Vector3 alvoLocal = afastarCamera ? (posOriginalCameraLocal + deslocamentoCameraLocal) : posOriginalCameraLocal;
        pontoDeCamera.localPosition = Vector3.Lerp(pontoDeCamera.localPosition, alvoLocal, velocidadeTransicaoCamera * Time.deltaTime);
    }

    private Vector3 ObterDirecaoRadialTentaculo(float anguloGraus)
    {
        Quaternion rot = Quaternion.Euler(0f, anguloGraus, 0f);
        return (rot * transform.forward).normalized;
    }

    private Vector3 ObterPosicaoChao()
    {
        if (scriptMovimento != null && scriptMovimento.groundCheck != null)
        {
            return scriptMovimento.groundCheck.position;
        }
        return transform.position;
    }

    private Vector3 CalcularBezierCubica(float t, Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3)
    {
        float u = 1f - t;
        float tt = t * t;
        float uu = u * u;
        float uuu = uu * u;
        float ttt = tt * t;

        return (uuu * p0) + (3f * uu * t * p1) + (3f * u * tt * p2) + (ttt * p3);
    }

    private Vector3 CalcularTangenteBezierCubica(float t, Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3)
    {
        float u = 1f - t;
        return (3f * u * u * (p1 - p0)) + (6f * u * t * (p2 - p1)) + (3f * t * t * (p3 - p2));
    }

    public void FinalizarOuCancelarTudo(bool forcarVoltaIdleImediata = false)
    {
        faseAtual = FaseHabilidade.Inativa;
        afastarCamera = false;
        timerFaseAtual = 0f;
        timerSeguranca = 0f;

        if (anim != null)
        {
            if (!string.IsNullOrEmpty(boolCarregando)) anim.SetBool(boolCarregando, false);
            if (!string.IsNullOrEmpty(triggerIniciarCarregamento)) anim.ResetTrigger(triggerIniciarCarregamento);
            if (!string.IsNullOrEmpty(triggerConfirmouTentaculos)) anim.ResetTrigger(triggerConfirmouTentaculos);
            if (!string.IsNullOrEmpty(triggerDescerBater)) anim.ResetTrigger(triggerDescerBater);

            if (forcarVoltaIdleImediata && !string.IsNullOrEmpty(nomeEstadoIdle))
            {
                anim.CrossFadeInFixedTime(nomeEstadoIdle, 0.08f, 0);
            }
        }

        if (arcoCarregamento3D != null)
{
    arcoCarregamento3D.CancelarCarregamento();
}

        RestaurarControlePersonagem();
        LimparObjetosDeAgua();
    }

    private void LimparObjetosDeAgua()
    {
        for (int i = 0; i < listaTentaculos.Count; i++)
        {
            DadosTentaculoUnico t = listaTentaculos[i];
            if (t.inimigoPreso != null)
            {
                SoltarInimigoPresoNoChao(t, t.inimigoPreso.transform.position);
                t.inimigoPreso = null;
            }

            if (t.malhaDeformavel != null)
            {
                Destroy(t.malhaDeformavel);
            }

            if (t.objetoTentaculo != null)
            {
                Destroy(t.objetoTentaculo.gameObject);
            }
        }
        listaTentaculos.Clear();

        if (containerBaseAtiva != null)
        {
            if (baseEhObjetoDaCena)
            {
                containerBaseAtiva.gameObject.SetActive(false);
            }
            else
            {
                Destroy(containerBaseAtiva.gameObject);
            }
            containerBaseAtiva = null;
        }
    }

    void OnDrawGizmos()
    {
        if (!mostrarGizmosNaCena) return;

        Vector3 posChao = ObterPosicaoChao() + Vector3.up * offsetAlturaBaseChao;
        float raioDisco = tamanhoBaseX_Z * 0.5f;

        DesenharCilindroPlanoGizmo(posChao, raioDisco, alturaBaseY, new Color(0f, 0.9f, 1f, 0.95f));
        DesenharCirculoPlanoGizmo(posChao + Vector3.up * (alturaBaseY * 0.5f), distanciaSaidaNaBase, Color.cyan);
        DesenharCirculoPlanoGizmo(posChao, raioBuscaInimigos, new Color(0f, 0.4f, 1f, 0.35f));

        float alcanceTotalSlam = distanciaSaidaNaBase + Mathf.Max(2.0f, distanciaBaterNoChao);
        DesenharCirculoPlanoGizmo(posChao + Vector3.up * alturaMinimaBaterNoChao, alcanceTotalSlam, new Color(1f, 0.2f, 0.2f, 0.7f));

        if (Application.isPlaying && travaTotalAtiva)
        {
            DesenharCirculoPlanoGizmo(new Vector3(posicaoTravadaMundo.x, posChao.y + 0.1f, posicaoTravadaMundo.z), 0.75f, Color.red);
        }

        if (pontosAlvoDosTentaculos != null && pontosAlvoDosTentaculos.Length > 0)
        {
            for (int i = 0; i < pontosAlvoDosTentaculos.Length; i++)
            {
                Transform pt = pontosAlvoDosTentaculos[i];
                if (pt == null) continue;

                Vector3 dir = pt.position - posChao;
                dir.y = 0f;
                Vector3 dirNorm = dir.sqrMagnitude > 0.01f ? dir.normalized : transform.forward;
                Vector3 posSaidaBase = posChao + dirNorm * distanciaSaidaNaBase + Vector3.up * (alturaBaseY * 0.5f);

                Gizmos.color = Color.cyan;
                Gizmos.DrawSphere(posSaidaBase, 0.35f);

                Gizmos.color = Color.blue;
                Gizmos.DrawSphere(pt.position, 0.5f);

                CalcularPontosControleCurvaIdle(posSaidaBase, pt.position, dirNorm, out Vector3 p1, out Vector3 p2);

                Gizmos.color = Color.yellow;
                Vector3 ant = posSaidaBase;
                for (int s = 1; s <= 14; s++)
                {
                    Vector3 prox = CalcularBezierCubica(s / 14f, posSaidaBase, p1, p2, pt.position);
                    Gizmos.DrawLine(ant, prox);
                    ant = prox;
                }

                float distHorizontalSubida = distanciaSaidaNaBase + Mathf.Max(1.0f, aberturaAoSubir);
                Vector3 pontoTopoSubida = posChao + (dirNorm * distHorizontalSubida) + (Vector3.up * alturaExtraAoSubir);
                Gizmos.color = Color.magenta;
                Gizmos.DrawWireSphere(pontoTopoSubida, 0.7f);
                Gizmos.DrawLine(posSaidaBase, pontoTopoSubida);

                Vector3 pontoImpactoChao = posChao + (dirNorm * alcanceTotalSlam) + Vector3.up * (alturaMinimaBaterNoChao + grossuraPontaTentaculo * 0.5f);
                Gizmos.color = Color.red;
                Gizmos.DrawSphere(pontoImpactoChao, 0.6f);
                Gizmos.DrawLine(pontoTopoSubida, pontoImpactoChao);
            }
        }
    }

    private void DesenharCilindroPlanoGizmo(Vector3 centroBaseInferior, float raio, float altura, Color cor)
    {
        Gizmos.color = cor;
        Vector3 centroTopo = centroBaseInferior + Vector3.up * altura;

        int lados = 36;
        Vector3 pontoAntBaixo = Vector3.zero;
        Vector3 pontoAntAlto = Vector3.zero;

        for (int i = 0; i <= lados; i++)
        {
            float angulo = (i / (float)lados) * Mathf.PI * 2f;
            Vector3 offset = new Vector3(Mathf.Cos(angulo) * raio, 0f, Mathf.Sin(angulo) * raio);

            Vector3 pBaixo = centroBaseInferior + offset;
            Vector3 pAlto = centroTopo + offset;

            if (i > 0)
            {
                Gizmos.DrawLine(pontoAntBaixo, pBaixo);
                Gizmos.DrawLine(pontoAntAlto, pAlto);
            }

            if (i % 3 == 0 && i < lados)
            {
                Gizmos.DrawLine(pBaixo, pAlto);
            }

            pontoAntBaixo = pBaixo;
            pontoAntAlto = pAlto;
        }
    }

    private void DesenharCirculoPlanoGizmo(Vector3 centro, float raio, Color cor)
    {
        Gizmos.color = cor;
        int lados = 36;
        Vector3 ant = Vector3.zero;

        for (int i = 0; i <= lados; i++)
        {
            float angulo = (i / (float)lados) * Mathf.PI * 2f;
            Vector3 atual = centro + new Vector3(Mathf.Cos(angulo) * raio, 0f, Mathf.Sin(angulo) * raio);
            if (i > 0) Gizmos.DrawLine(ant, atual);
            ant = atual;
        }
    }
}