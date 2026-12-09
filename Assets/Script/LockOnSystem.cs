using UnityEngine;
using UnityEngine.InputSystem;
using Unity.Cinemachine;
using System.Collections.Generic;

public class LockOnSystem : MonoBehaviour
{
    public static LockOnSystem Instancia { get; private set; }

    [Header("Input (R3 + Teclado/Mouse)")]
    [SerializeField] private InputActionReference controleLockOn;
    [SerializeField] private bool lerR3ETabDiretoComoBackup = true;
    [SerializeField] private float tempoSegurarParaCancelar = 0.3f;

    [Header("Detecção e Alcance")]
    [SerializeField] private float alcanceDeteccao = 26f;
    [SerializeField] private float distanciaMaximaQuebra = 36f;
    [SerializeField] private LayerMask layerInimigos;
    [SerializeField] private LayerMask layerObstaculos;
    [SerializeField] private bool exigirLinhaDeVisaoParaTravar = true;
    [SerializeField] private float pesoAlinhamentoCamera = 1.6f;

    [Header("Regras de Comportamento")]
    [SerializeField] private bool trocarAutomaticoSeAlvoMorrer = true;
    [SerializeField] private bool manterMiraAoTrocarPersonagem = true;

    [Header("Câmera Dinâmica (Estilo Ocarina of Time 3D)")]
    [SerializeField] private CinemachineCamera camLockOn;
    [SerializeField] private float distanciaRefPerto = 5f;
    [SerializeField] private float distanciaRefLonge = 20f;
    [SerializeField] private float distanciaCameraPerto = 11f;
    [SerializeField] private float distanciaCameraLonge = 18.5f;
    [SerializeField] private float alturaCameraPerto = 4.6f;
    [SerializeField] private float alturaCameraLonge = 7.8f;
    [SerializeField, Range(0f, 60f)] private float anguloDiagonalPerto = 32f;
    [SerializeField, Range(0f, 45f)] private float anguloDiagonalLonge = 16f;
    [SerializeField] private bool escolherLadoAutomaticoAoTravar = true;
    [SerializeField] private float ladoPadraoCamera = 1f;
    [SerializeField, Range(0f, 0.5f)] private float pesoAncoraMeioPerto = 0.35f;
    [SerializeField, Range(0f, 0.5f)] private float pesoAncoraMeioLonge = 0.08f;
    [SerializeField, Range(0.2f, 0.9f)] private float pesoFocoAlvoPerto = 0.48f;
    [SerializeField, Range(0.2f, 0.9f)] private float pesoFocoAlvoLonge = 0.65f;
    [SerializeField] private float alturaFocoPlayer = 1.6f;
    [SerializeField] private float tempoSuavizacaoPosicao = 0.18f;
    [SerializeField] private float tempoSuavizacaoOlhar = 0.12f;
    [SerializeField] private float raioColisaoCamera = 0.45f;
    [SerializeField] private LayerMask layerColisaoCamera;

    [Header("Feedback Visual Modular")]
    [SerializeField] private LockOnIndicator prefabIndicador;

    [Header("Debug e Gizmos")]
    [SerializeField] private bool mostrarGizmos = true;
    [SerializeField] private bool mostrarLogsDebug = false;
    [SerializeField] private bool debugMiraAtiva;
    [SerializeField] private string debugNomeAlvoAtual;
    [SerializeField] private int debugAlvosNoAlcance;
    [SerializeField] private float debugDistanciaParaAlvo;
    [SerializeField] private float debugTimerSegurarR3;

    public LockOnTarget CurrentTarget { get; private set; }
    public bool HasTarget => CurrentTarget != null && CurrentTarget.EstaValido;
    public Transform CurrentTargetTransform => HasTarget ? CurrentTarget.transform : null;
    public IdentidadePersonagem PersonagemAtivo => personagemAtivoAtual;

    private IdentidadePersonagem personagemAtivoAtual;
    private IdentidadePersonagem ultimoPersonagemAtivo;
    private LockOnIndicator indicadorInstancia;
    private Transform pivoPosicaoCamera;
    private Transform pivoOlharCamera;

    private readonly List<LockOnTarget> alvosJaCiclados = new List<LockOnTarget>();
    private float timerBuscaPersonagem = 0f;
    private float timerSegurar = 0f;
    private bool estavaPressionadoNoFrameAnterior = false;
    private bool segurandoComMiraAtiva = false;
    private bool cancelouPorSegurar = false;

    private float ladoCameraAtual = 1f;
    private Vector3 velocidadeSuavizacaoPos = Vector3.zero;
    private Vector3 velocidadeSuavizacaoOlhar = Vector3.zero;

    void Awake()
    {
        if (Instancia != null && Instancia != this)
        {
            Destroy(gameObject);
            return;
        }
        Instancia = this;

        ladoCameraAtual = ladoPadraoCamera >= 0f ? 1f : -1f;
        CriarPivosDeCamera();
    }

    void OnEnable()
    {
        if (controleLockOn != null && controleLockOn.action != null)
        {
            controleLockOn.action.Enable();
        }
    }

    void OnDisable()
    {
        if (controleLockOn != null && controleLockOn.action != null)
        {
            controleLockOn.action.Disable();
        }
    }

    void OnDestroy()
    {
        if (Instancia == this)
        {
            Instancia = null;
        }
    }

    void Start()
    {
        AtualizarPersonagemAtivo();
        ultimoPersonagemAtivo = personagemAtivoAtual;

        if (camLockOn != null)
        {
            camLockOn.Follow = pivoPosicaoCamera;
            camLockOn.LookAt = pivoOlharCamera;
            camLockOn.gameObject.SetActive(false);
        }

        if (prefabIndicador != null)
        {
            indicadorInstancia = Instantiate(prefabIndicador);
            indicadorInstancia.Ocultar();
        }
    }

    void Update()
    {
        timerBuscaPersonagem -= Time.deltaTime;
        if (timerBuscaPersonagem <= 0f || personagemAtivoAtual == null || !personagemAtivoAtual.isPlayerControlled)
        {
            timerBuscaPersonagem = 0.1f;
            AtualizarPersonagemAtivo();
        }

        VerificarTrocaDePersonagem();
        ProcessarInputLockOn();
        ValidarAlvoAtual();

        if (!HasTarget && camLockOn != null && camLockOn.gameObject.activeSelf)
        {
            camLockOn.gameObject.SetActive(false);
        }

        AtualizarStatusDebug();
    }

    void LateUpdate()
    {
        if (!HasTarget || personagemAtivoAtual == null) return;
        AtualizarPivosDeCamera(false);
    }

    public bool EstaAtivoParaPersonagem(IdentidadePersonagem id)
    {
        if (!HasTarget) return false;
        if (id == null) return true;
        return id.isPlayerControlled && personagemAtivoAtual == id;
    }

    public bool EstaAtivoParaTransform(Transform t)
    {
        if (!HasTarget || t == null) return false;
        if (personagemAtivoAtual == null) return true;
        return t == personagemAtivoAtual.transform || t.IsChildOf(personagemAtivoAtual.transform);
    }

    public Vector3 ObterPosicaoMiraAtual()
    {
        if (HasTarget) return CurrentTarget.ObterPosicaoMira();
        return Vector3.zero;
    }

    public void DestravarMira()
    {
        if (mostrarLogsDebug && CurrentTarget != null)
        {
            Debug.Log("[LockOn] Mira destravada.");
        }

        CurrentTarget = null;
        alvosJaCiclados.Clear();
        segurandoComMiraAtiva = false;
        timerSegurar = 0f;

        if (indicadorInstancia != null)
        {
            indicadorInstancia.Ocultar();
        }

        if (camLockOn != null && camLockOn.gameObject.activeSelf)
        {
            camLockOn.gameObject.SetActive(false);
        }
    }

    private bool LerBotaoLockOnPressionado()
    {
        if (controleLockOn != null && controleLockOn.action != null)
        {
            if (controleLockOn.action.IsPressed() || controleLockOn.action.ReadValue<float>() > 0.5f)
            {
                return true;
            }
        }

        if (lerR3ETabDiretoComoBackup)
        {
            if (Gamepad.current != null && Gamepad.current.rightStickButton.isPressed) return true;
            if (Keyboard.current != null && Keyboard.current.tabKey.isPressed) return true;
            if (Mouse.current != null && Mouse.current.middleButton.isPressed) return true;
        }

        return false;
    }

    private void ProcessarInputLockOn()
    {
        if (!GameplayLockManager.EstaLiberado(MecanicaJogo.LockOn))
        {
            if (HasTarget)
            {
                DestravarMira();
            }

            estavaPressionadoNoFrameAnterior = false;
            segurandoComMiraAtiva = false;
            cancelouPorSegurar = false;
            timerSegurar = 0f;
            return;
        }

        bool pressionadoAgora = LerBotaoLockOnPressionado();
        bool pressionouNesteFrame = pressionadoAgora && !estavaPressionadoNoFrameAnterior;
        bool soltouNesteFrame = !pressionadoAgora && estavaPressionadoNoFrameAnterior;
        estavaPressionadoNoFrameAnterior = pressionadoAgora;

        if (pressionouNesteFrame)
        {
            if (!HasTarget)
            {
                TentarTravarMelhorAlvo(null);
                segurandoComMiraAtiva = false;
                cancelouPorSegurar = false;
                timerSegurar = 0f;
            }
            else
            {
                segurandoComMiraAtiva = true;
                cancelouPorSegurar = false;
                timerSegurar = 0f;
            }
        }

        if (segurandoComMiraAtiva && pressionadoAgora)
        {
            timerSegurar += Time.unscaledDeltaTime;
            if (timerSegurar >= tempoSegurarParaCancelar)
            {
                if (mostrarLogsDebug) Debug.Log("[LockOn] Cancelado ao segurar R3.");
                DestravarMira();
                cancelouPorSegurar = true;
                segurandoComMiraAtiva = false;
            }
        }

        if (soltouNesteFrame)
        {
            if (segurandoComMiraAtiva && !cancelouPorSegurar && HasTarget)
            {
                CiclarParaProximoAlvoOuDesligar();
            }

            segurandoComMiraAtiva = false;
            cancelouPorSegurar = false;
            timerSegurar = 0f;
        }
    }

    private void VerificarTrocaDePersonagem()
    {
        if (personagemAtivoAtual == ultimoPersonagemAtivo) return;

        ultimoPersonagemAtivo = personagemAtivoAtual;

        if (!HasTarget) return;

        if (!manterMiraAoTrocarPersonagem || personagemAtivoAtual == null)
        {
            DestravarMira();
        }
    }

    private void ValidarAlvoAtual()
    {
        if (CurrentTarget == null) return;

        if (personagemAtivoAtual == null || !personagemAtivoAtual.gameObject.activeInHierarchy)
        {
            DestravarMira();
            return;
        }

        if (!CurrentTarget.EstaValido)
        {
            LockOnTarget alvoAntigo = CurrentTarget;
            if (trocarAutomaticoSeAlvoMorrer)
            {
                if (!TentarTravarMelhorAlvo(alvoAntigo))
                {
                    DestravarMira();
                }
            }
            else
            {
                DestravarMira();
            }
            return;
        }

        float distancia = Vector3.Distance(personagemAtivoAtual.transform.position, CurrentTarget.transform.position);
        if (distancia > distanciaMaximaQuebra)
        {
            DestravarMira();
        }
    }

    private bool TentarTravarMelhorAlvo(LockOnTarget ignorar)
    {
        List<LockOnTarget> candidatos = BuscarAlvosValidosNoAlcance(ignorar);
        debugAlvosNoAlcance = candidatos.Count + (ignorar != null && ignorar.EstaValido ? 1 : 0);

        if (candidatos.Count == 0) return false;

        DefinirAlvoTravado(candidatos[0], true);
        return true;
    }

    private void CiclarParaProximoAlvoOuDesligar()
    {
        List<LockOnTarget> candidatos = BuscarAlvosValidosNoAlcance(CurrentTarget);
        debugAlvosNoAlcance = candidatos.Count + (HasTarget ? 1 : 0);

        if (candidatos.Count == 0)
        {
            if (mostrarLogsDebug) Debug.Log("[LockOn] Nenhum outro inimigo por perto. Destravando.");
            DestravarMira();
            return;
        }

        LockOnTarget proximoNaoCiclado = null;
        for (int i = 0; i < candidatos.Count; i++)
        {
            if (!alvosJaCiclados.Contains(candidatos[i]))
            {
                proximoNaoCiclado = candidatos[i];
                break;
            }
        }

        if (proximoNaoCiclado == null)
        {
            alvosJaCiclados.Clear();
            if (CurrentTarget != null) alvosJaCiclados.Add(CurrentTarget);
            proximoNaoCiclado = candidatos[0];
        }

        if (mostrarLogsDebug) Debug.Log("[LockOn] Trocou alvo para: " + proximoNaoCiclado.name);
        DefinirAlvoTravado(proximoNaoCiclado, false);
    }

    private void DefinirAlvoTravado(LockOnTarget novoAlvo, bool primeiroTrave)
    {
        if (novoAlvo == null || !novoAlvo.EstaValido)
        {
            DestravarMira();
            return;
        }

        bool estavaSemMira = !HasTarget;
        CurrentTarget = novoAlvo;

        if (primeiroTrave || estavaSemMira)
        {
            alvosJaCiclados.Clear();
            EscolherLadoInicialCamera();
        }

        if (!alvosJaCiclados.Contains(novoAlvo))
        {
            alvosJaCiclados.Add(novoAlvo);
        }

        if (mostrarLogsDebug) Debug.Log("[LockOn] Travado em: " + novoAlvo.name);

        if (indicadorInstancia != null)
        {
            indicadorInstancia.DefinirAlvo(novoAlvo, estavaSemMira);
        }

        if (camLockOn != null)
        {
            AtualizarPivosDeCamera(estavaSemMira);
            if (!camLockOn.gameObject.activeSelf)
            {
                camLockOn.gameObject.SetActive(true);
            }
        }
    }

    private void EscolherLadoInicialCamera()
    {
        if (!escolherLadoAutomaticoAoTravar || Camera.main == null || personagemAtivoAtual == null || CurrentTarget == null)
        {
            ladoCameraAtual = ladoPadraoCamera >= 0f ? 1f : -1f;
            return;
        }

        Vector3 dirParaAlvo = CurrentTarget.transform.position - personagemAtivoAtual.transform.position;
        dirParaAlvo.y = 0f;
        if (dirParaAlvo.sqrMagnitude < 0.01f)
        {
            ladoCameraAtual = ladoPadraoCamera >= 0f ? 1f : -1f;
            return;
        }

        Vector3 eixoDireita = Vector3.Cross(Vector3.up, dirParaAlvo.normalized);
        Vector3 offsetCamAtual = Camera.main.transform.position - personagemAtivoAtual.transform.position;
        float projecaoDireita = Vector3.Dot(offsetCamAtual, eixoDireita);

        ladoCameraAtual = projecaoDireita >= 0f ? 1f : -1f;
    }

    private List<LockOnTarget> BuscarAlvosValidosNoAlcance(LockOnTarget ignorar)
    {
        List<LockOnTarget> resultados = new List<LockOnTarget>();
        if (personagemAtivoAtual == null) return resultados;

        Vector3 origemPlayer = personagemAtivoAtual.transform.position;
        LayerMask mascara = layerInimigos.value != 0 ? layerInimigos : ~0;
        Collider[] hits = Physics.OverlapSphere(origemPlayer, alcanceDeteccao, mascara, QueryTriggerInteraction.Collide);

        HashSet<LockOnTarget> vistos = new HashSet<LockOnTarget>();
        List<(LockOnTarget alvo, float pontuacao)> pontuados = new List<(LockOnTarget, float)>();

        Transform camTransform = Camera.main != null ? Camera.main.transform : personagemAtivoAtual.transform;
        Vector3 dirCam = camTransform.forward;
        dirCam.y = 0f;
        if (dirCam.sqrMagnitude > 0.001f) dirCam.Normalize();
        else dirCam = personagemAtivoAtual.transform.forward;

        Vector3 origemVisao = origemPlayer + Vector3.up * alturaFocoPlayer;

        for (int i = 0; i < hits.Length; i++)
        {
            if (hits[i] == null) continue;

            LockOnTarget alvo = hits[i].GetComponentInParent<LockOnTarget>();
            if (alvo == null || alvo == ignorar || !alvo.EstaValido) continue;
            if (!vistos.Add(alvo)) continue;

            Vector3 posMira = alvo.ObterPosicaoMira();
            Vector3 vetorParaAlvo = posMira - origemVisao;
            float distancia = vetorParaAlvo.magnitude;
            if (distancia > alcanceDeteccao) continue;

            if (exigirLinhaDeVisaoParaTravar && TemObstaculoRealNoCaminho(origemVisao, posMira, alvo))
            {
                continue;
            }

            Vector3 dirPlana = alvo.transform.position - origemPlayer;
            dirPlana.y = 0f;
            float dot = dirPlana.sqrMagnitude > 0.001f ? Vector3.Dot(dirCam, dirPlana.normalized) : 1f;

            float penalidadeVisibilidade = 1f;
            if (Camera.main != null)
            {
                Vector3 vp = Camera.main.WorldToViewportPoint(posMira);
                bool naTela = vp.z > 0f && vp.x >= 0f && vp.x <= 1f && vp.y >= 0f && vp.y <= 1f;
                if (!naTela) penalidadeVisibilidade = 1.6f;
            }

            float fatorDistancia = distancia / Mathf.Max(1f, alcanceDeteccao);
            float fatorAngulo = (1f - dot) * 0.5f;
            float pontuacao = (fatorDistancia + fatorAngulo * pesoAlinhamentoCamera) * penalidadeVisibilidade;

            pontuados.Add((alvo, pontuacao));
        }

        pontuados.Sort((a, b) => a.pontuacao.CompareTo(b.pontuacao));

        for (int i = 0; i < pontuados.Count; i++)
        {
            resultados.Add(pontuados[i].alvo);
        }

        return resultados;
    }

    private bool TemObstaculoRealNoCaminho(Vector3 origem, Vector3 destino, LockOnTarget alvoDestino)
    {
        if (layerObstaculos.value == 0) return false;

        Vector3 vetor = destino - origem;
        float dist = vetor.magnitude;
        if (dist <= 0.1f) return false;

        RaycastHit[] hits = Physics.RaycastAll(origem, vetor / dist, dist, layerObstaculos, QueryTriggerInteraction.Ignore);
        for (int i = 0; i < hits.Length; i++)
        {
            Transform ht = hits[i].transform;
            if (ht == null) continue;
            if (EhPersonagemOuAlvo(ht, alvoDestino)) continue;
            return true;
        }

        return false;
    }

    private bool EhPersonagemOuAlvo(Transform ht, LockOnTarget alvoExtra)
    {
        if (personagemAtivoAtual != null && (ht == personagemAtivoAtual.transform || ht.IsChildOf(personagemAtivoAtual.transform))) return true;
        if (alvoExtra != null && (ht == alvoExtra.transform || ht.IsChildOf(alvoExtra.transform))) return true;
        if (ht.GetComponentInParent<IdentidadePersonagem>() != null) return true;
        if (ht.GetComponentInParent<LockOnTarget>() != null) return true;
        return false;
    }

    private void CriarPivosDeCamera()
    {
        GameObject objPos = new GameObject("LockOn_PivoPosicaoCamera");
        objPos.transform.SetParent(transform);
        pivoPosicaoCamera = objPos.transform;

        GameObject objOlhar = new GameObject("LockOn_PivoOlharCamera");
        objOlhar.transform.SetParent(transform);
        pivoOlharCamera = objOlhar.transform;
    }

    private void AtualizarPivosDeCamera(bool instantaneo)
    {
        if (personagemAtivoAtual == null || CurrentTarget == null) return;

        Vector3 posPlayer = personagemAtivoAtual.transform.position;
        Vector3 posAlvo = CurrentTarget.transform.position;
        Vector3 focoPlayer = posPlayer + Vector3.up * alturaFocoPlayer;
        Vector3 focoAlvo = CurrentTarget.ObterPosicaoMira();

        Vector3 vetorPlano = posAlvo - posPlayer;
        vetorPlano.y = 0f;
        float distPlana = vetorPlano.magnitude;

        Vector3 dirParaAlvo = distPlana > 0.01f ? (vetorPlano / distPlana) : personagemAtivoAtual.transform.forward;
        dirParaAlvo.y = 0f;
        if (dirParaAlvo.sqrMagnitude < 0.001f) dirParaAlvo = Vector3.forward;
        dirParaAlvo.Normalize();

        float tDist = Mathf.InverseLerp(distanciaRefPerto, Mathf.Max(distanciaRefPerto + 0.5f, distanciaRefLonge), distPlana);

        float distCam = Mathf.Lerp(distanciaCameraPerto, distanciaCameraLonge, tDist);
        float altCam = Mathf.Lerp(alturaCameraPerto, alturaCameraLonge, tDist);
        float anguloDiag = Mathf.Lerp(anguloDiagonalPerto, anguloDiagonalLonge, tDist);
        float pesoAncora = Mathf.Lerp(pesoAncoraMeioPerto, pesoAncoraMeioLonge, tDist);
        float pesoOlhar = Mathf.Lerp(pesoFocoAlvoPerto, pesoFocoAlvoLonge, tDist);

        Vector3 ancora = Vector3.Lerp(posPlayer, posAlvo, pesoAncora);
        Vector3 dirAtrasInclinada = Quaternion.Euler(0f, -ladoCameraAtual * anguloDiag, 0f) * (-dirParaAlvo);
        Vector3 posDesejada = ancora + (dirAtrasInclinada * distCam) + (Vector3.up * altCam);

        Vector3 origemColisao = Vector3.Lerp(focoPlayer, focoAlvo, pesoAncora * 0.5f);
        posDesejada = ResolverColisaoCamera(origemColisao, posDesejada);

        Vector3 olharDesejado = Vector3.Lerp(focoPlayer, focoAlvo, pesoOlhar);

        if (instantaneo)
        {
            pivoPosicaoCamera.position = posDesejada;
            pivoOlharCamera.position = olharDesejado;
            velocidadeSuavizacaoPos = Vector3.zero;
            velocidadeSuavizacaoOlhar = Vector3.zero;
        }
        else
        {
            pivoPosicaoCamera.position = Vector3.SmoothDamp(
                pivoPosicaoCamera.position,
                posDesejada,
                ref velocidadeSuavizacaoPos,
                Mathf.Max(0.02f, tempoSuavizacaoPosicao)
            );
            pivoOlharCamera.position = Vector3.SmoothDamp(
                pivoOlharCamera.position,
                olharDesejado,
                ref velocidadeSuavizacaoOlhar,
                Mathf.Max(0.02f, tempoSuavizacaoOlhar)
            );
        }
    }

    private Vector3 ResolverColisaoCamera(Vector3 origem, Vector3 destino)
    {
        if (layerColisaoCamera.value == 0) return destino;

        Vector3 vetor = destino - origem;
        float dist = vetor.magnitude;
        if (dist <= 0.1f) return destino;

        Vector3 dir = vetor / dist;
        RaycastHit[] hits = Physics.SphereCastAll(origem, raioColisaoCamera, dir, dist, layerColisaoCamera, QueryTriggerInteraction.Ignore);

        float menorDistValida = dist;
        for (int i = 0; i < hits.Length; i++)
        {
            Transform ht = hits[i].transform;
            if (ht == null) continue;
            if (EhPersonagemOuAlvo(ht, CurrentTarget)) continue;

            if (hits[i].distance > 0.05f && hits[i].distance < menorDistValida)
            {
                menorDistValida = hits[i].distance;
            }
        }

        if (menorDistValida < dist)
        {
            float distSegura = Mathf.Max(2.5f, menorDistValida - raioColisaoCamera);
            return origem + dir * distSegura;
        }

        return destino;
    }

    private void AtualizarPersonagemAtivo()
    {
        IdentidadePersonagem[] todos = FindObjectsByType<IdentidadePersonagem>(FindObjectsSortMode.None);
        for (int i = 0; i < todos.Length; i++)
        {
            if (todos[i] != null && todos[i].gameObject.activeInHierarchy && todos[i].isPlayerControlled)
            {
                personagemAtivoAtual = todos[i];
                return;
            }
        }

        if (personagemAtivoAtual == null)
        {
            GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
            if (playerObj != null)
            {
                personagemAtivoAtual = playerObj.GetComponent<IdentidadePersonagem>();
            }
        }
    }

    private void AtualizarStatusDebug()
    {
        debugMiraAtiva = HasTarget;
        debugNomeAlvoAtual = HasTarget ? CurrentTarget.name : "Nenhum";
        debugTimerSegurarR3 = timerSegurar;
        debugDistanciaParaAlvo = (HasTarget && personagemAtivoAtual != null)
            ? Vector3.Distance(personagemAtivoAtual.transform.position, CurrentTarget.transform.position)
            : 0f;
    }

    void OnDrawGizmosSelected()
    {
        if (!mostrarGizmos) return;

        Transform refPlayer = personagemAtivoAtual != null ? personagemAtivoAtual.transform : null;
        if (refPlayer == null)
        {
            IdentidadePersonagem[] todos = FindObjectsByType<IdentidadePersonagem>(FindObjectsSortMode.None);
            for (int i = 0; i < todos.Length; i++)
            {
                if (todos[i] != null && todos[i].isPlayerControlled)
                {
                    refPlayer = todos[i].transform;
                    break;
                }
            }
        }

        Vector3 centro = refPlayer != null ? refPlayer.position : transform.position;

        Gizmos.color = new Color(0f, 0.9f, 1f, 0.55f);
        Gizmos.DrawWireSphere(centro, alcanceDeteccao);

        Gizmos.color = new Color(1f, 0.25f, 0.25f, 0.35f);
        Gizmos.DrawWireSphere(centro, distanciaMaximaQuebra);

        if (HasTarget && refPlayer != null)
        {
            Vector3 origem = refPlayer.position + Vector3.up * alturaFocoPlayer;
            Vector3 destino = CurrentTarget.ObterPosicaoMira();

            Gizmos.color = Color.yellow;
            Gizmos.DrawLine(origem, destino);
            Gizmos.DrawWireSphere(destino, 0.5f);

            if (pivoPosicaoCamera != null && pivoOlharCamera != null)
            {
                Gizmos.color = Color.magenta;
                Gizmos.DrawWireSphere(pivoPosicaoCamera.position, 0.45f);
                Gizmos.color = Color.green;
                Gizmos.DrawLine(pivoPosicaoCamera.position, pivoOlharCamera.position);
                Gizmos.DrawWireSphere(pivoOlharCamera.position, 0.3f);
            }
        }
    }
}