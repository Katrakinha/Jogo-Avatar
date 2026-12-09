using UnityEngine;
using UnityEngine.AI;
using System.Collections;
using System.Collections.Generic;

public class UniversalEnemy : MonoBehaviour
{
    public enum EnemyState
    {
        Spawn,
        Patrol,
        Suspicious,
        Surround,
        Attacking,
        JumpAttack,
        Recovery,
        Stunned,
        Dead
    }

    [Header("Configurações")]
    public EnemyData data;
    public Animator anim;

    [Header("Armas e Combate")]
    public GameObject hitboxAtaque;
    public Transform pontoDisparoFogo;

    [Header("Detecção, Alerta e Física")]
    public Transform pontoDaCabeca;
    public LayerMask playerLayer;
    public LayerMask obstacleLayer;
    [SerializeField] private float anguloVisaoFrontalMinimo = 120f;
    [SerializeField] private float raioPercepcao360 = 8.0f;
    [SerializeField] private bool alertaGrupoAoDetectar = true;
    [SerializeField] private float raioAlertaGrupo = 30.0f;
    [SerializeField] private float tempoFocoEmQuemBateu = 6.0f;

    [Header("Patrulha")]
    public Transform[] waypoints;
    [SerializeField] private float distanciaChegadaPatrulha = 1.5f;

    [Header("Spawn")]
    [SerializeField] private float duracaoSpawn = 0.5f;
    [SerializeField] private bool engajarDiretoNoSpawn = true;

    [Header("Cerco Contínuo e Guarda (Estilo Stalfos)")]
    [SerializeField, Range(0.35f, 1.1f)] private float multiplicadorVelocidadeOrbita = 0.7f;
    [SerializeField] private float velocidadeAngularOrbita = 28f;
    [SerializeField] private float tempoTrocaDirecaoOrbita = 4.5f;
    [SerializeField] private float amplitudePassoRadial = 1.8f;
    [SerializeField] private float velocidadeRespiracaoRadial = 1.15f;
    [SerializeField] private float intervaloEntrePausasGuarda = 3.6f;
    [SerializeField] private float tempoPausaEmGuardaMin = 0.6f;
    [SerializeField] private float tempoPausaEmGuardaMax = 1.5f;
    [SerializeField] private float margemDistanciaParaEncararPlayer = 5.5f;
    [SerializeField] private float velocidadeRotacaoCombate = 12.0f;
    [SerializeField] private float suavizacaoSpeedAnimator = 10.0f;

    [Header("Cadência e Hesitação com Token")]
    [SerializeField] private float tempoHesitacaoTokenMin = 0.7f;
    [SerializeField] private float tempoHesitacaoTokenMax = 1.5f;
    [SerializeField] private float tempoMaximoAproximacaoComToken = 4.0f;

    [Header("Ataque de Pulo no Ar (Jump Attack)")]
    [SerializeField] private bool habilitarJumpAttack = false;
    [SerializeField] private bool forcarApenasJumpAttack = false;
    [SerializeField] private bool usarAnimationEventsNoPulo = true;
    [SerializeField] private bool ativarHitboxAutomaticaAoPousar = true;
    [SerializeField] private float distanciaMinimaJumpAttack = 6.0f;
    [SerializeField] private float distanciaMaximaJumpAttack = 14.0f;
    [SerializeField, Range(0f, 1f)] private float chanceJumpAttack = 0.45f;
    [SerializeField] private float tempoTelegrafiaPulo = 0.65f;
    [SerializeField] private float tempoMaximoPrepSeguranca = 2.5f;
    [SerializeField] private float duracaoVooPulo = 0.85f;
    [SerializeField] private float alturaArcoPulo = 7.0f;
    [SerializeField, Range(0.5f, 1f)] private float momentoDispararAnimPouso = 0.72f;
    [SerializeField] private float distanciaParadaAntesDoPlayerNoPulo = 2.0f;
    [SerializeField] private float duracaoHitboxAterrissagem = 0.3f;
    [SerializeField] private float tempoMaximoPousoSeguranca = 2.0f;
    [SerializeField] private float cooldownJumpAttack = 5.0f;

    [Header("Recuperação (Recovery)")]
    [SerializeField] private float duracaoRecoveryNormal = 1.1f;
    [SerializeField] private float duracaoRecoveryJumpAttack = 1.4f;
    [SerializeField] private float duracaoMaximaAtaqueSeguranca = 2.4f;

    [Header("Parâmetros Opcionais do Animator")]
    [SerializeField] private string paramEmCombate = "EmCombate";
    [SerializeField] private string paramIsGuarding = "IsGuarding";
    [SerializeField] private string paramIsStrafing = "IsStrafing";
    [SerializeField] private string paramStrafeX = "StrafeX";
    [SerializeField] private string paramJumpPrep = "JumpPrep";
    [SerializeField] private string paramJumpAttack = "JumpAttack";
    [SerializeField] private string paramJumpLand = "JumpLand";
    [SerializeField] private string paramIsRecovering = "IsRecovering";

    [Header("Visualização (Gizmos)")]
    [SerializeField] private bool mostrarGizmos = true;
    [SerializeField] private int segmentosArcoGizmo = 20;

    [Header("Status (Somente Leitura)")]
    public EnemyState currentState;

    private NavMeshAgent agent;
    private Rigidbody rb;
    private Transform playerTarget;
    private HashSet<string> parametrosAnimator = new HashSet<string>();

    private int currentWaypointIndex = 0;
    private bool isWaiting = false;

    private float temporizadorSuspeita = 0f;
    private float tempoSemVerJogador = 0f;
    private bool vendoJogadorAgora = false;

    private float vidaAtual;
    private float timerCooldownAtaque = 0f;
    private float timerCooldownJump = 0f;
    private float timerSpawn = 0f;
    private float timerRecovery = 0f;
    private float timerSegurancaAtaque = 0f;
    private float timerAproximacaoToken = 0f;
    private float timerHesitacaoToken = 0f;
    private float timerTravaAggroDano = 0f;

    private float direcaoOrbita = 1f;
    private float timerTrocaOrbita = 0f;
    private float faseRadialAleatoria = 0f;
    private float timerProximaPausaGuarda = 0f;
    private float timerDuracaoPausaGuarda = 0f;
    private bool estaPausadoEmGuarda = false;
    private float velocidadeAnimAtual = 0f;
    private bool decidiuPularComTokenAtual = false;
    private bool avaliouTipoAtaqueComToken = false;
    private bool rbEraKinematicOriginal = false;
    private bool modificouRigidbodyNoPulo = false;

    private bool eventoIniciarSaltoRecebido = false;
    private bool eventoFimJumpAttackRecebido = false;

    private Coroutine rotinaStunAtual;
    private Coroutine rotinaKnockback;
    private Coroutine rotinaEsperaPatrulha;
    private Coroutine rotinaJumpAttack;
    private Coroutine rotinaQuedaSeguranca;

    void Awake()
    {
        agent = GetComponent<NavMeshAgent>();
        rb = GetComponent<Rigidbody>();
        if (anim == null) anim = GetComponentInChildren<Animator>();
        MapearParametrosAnimator();
    }

    void Start()
    {
        if (data != null) vidaAtual = data.vidaMaxima;
        if (hitboxAtaque != null) hitboxAtaque.SetActive(false);

        IgnorarColisaoComJogadores();

        direcaoOrbita = Random.value > 0.5f ? 1f : -1f;
        faseRadialAleatoria = Random.Range(0f, 10f);
        timerTrocaOrbita = Random.Range(tempoTrocaDirecaoOrbita * 0.6f, tempoTrocaDirecaoOrbita * 1.4f);
        timerProximaPausaGuarda = Random.Range(intervaloEntrePausasGuarda * 0.6f, intervaloEntrePausasGuarda * 1.3f);

        currentState = EnemyState.Spawn;
        timerSpawn = duracaoSpawn;

        if (agent != null && agent.enabled && !agent.isOnNavMesh)
        {
            if (NavMesh.SamplePosition(transform.position, out NavMeshHit hitNav, 5f, NavMesh.AllAreas))
            {
                agent.Warp(hitNav.position);
            }
        }

        if (agent != null && agent.enabled && agent.isOnNavMesh)
        {
            agent.isStopped = true;
            agent.velocity = Vector3.zero;
        }
    }

    void OnDisable()
    {
        RestaurarFisicaAposPulo();
        if (DiretorDeCombate.Instancia != null)
        {
            DiretorDeCombate.Instancia.RemoverDeCombate(this);
        }
    }

    void OnDestroy()
    {
        if (DiretorDeCombate.Instancia != null)
        {
            DiretorDeCombate.Instancia.RemoverDeCombate(this);
        }
    }

    void Update()
    {
        if (data == null || currentState == EnemyState.Dead) return;

        if (timerCooldownAtaque > 0f) timerCooldownAtaque -= Time.deltaTime;
        if (timerCooldownJump > 0f) timerCooldownJump -= Time.deltaTime;
        if (timerTravaAggroDano > 0f) timerTravaAggroDano -= Time.deltaTime;

        if (currentState == EnemyState.JumpAttack)
        {
            velocidadeAnimAtual = 0f;
            AtualizarAnimadorLocomocao(0f, false, false, 0f);
            return;
        }

        if (agent == null || !agent.enabled || !agent.isOnNavMesh) return;

        switch (currentState)
        {
            case EnemyState.Spawn:
                RotinaSpawn();
                break;

            case EnemyState.Patrol:
                if (isWaiting)
                {
                    velocidadeAnimAtual = 0f;
                    AtualizarAnimadorLocomocao(0f, false, false, 0f);
                }
                else
                {
                    AtualizarAnimadorLocomocao(agent.velocity.magnitude, false, false, 0f);
                }
                ProcurarJogador();
                RotinaPatrulha();
                break;

            case EnemyState.Suspicious:
                velocidadeAnimAtual = 0f;
                AtualizarAnimadorLocomocao(0f, false, false, 0f);
                ProcurarJogador();
                RotinaSuspeita();
                break;

            case EnemyState.Surround:
                RotinaCerco();
                break;

            case EnemyState.Attacking:
                velocidadeAnimAtual = 0f;
                AtualizarAnimadorLocomocao(0f, false, false, 0f);
                OlharParaAlvo(playerTarget, velocidadeRotacaoCombate * 0.7f);
                timerSegurancaAtaque -= Time.deltaTime;
                if (timerSegurancaAtaque <= 0f)
                {
                    AnimEvent_FimDoAtaque();
                }
                break;

            case EnemyState.Recovery:
                velocidadeAnimAtual = 0f;
                AtualizarAnimadorLocomocao(0f, true, false, 0f);
                OlharParaAlvo(playerTarget, velocidadeRotacaoCombate * 0.7f);
                RotinaRecovery();
                break;

            case EnemyState.Stunned:
                velocidadeAnimAtual = 0f;
                AtualizarAnimadorLocomocao(0f, false, false, 0f);
                break;
        }
    }

    public void AnimEvent_LigarHitbox()
    {
        if (currentState != EnemyState.Attacking && currentState != EnemyState.JumpAttack) return;
        if (hitboxAtaque != null) hitboxAtaque.SetActive(true);
    }

    public void AnimEvent_DesligarHitbox()
    {
        if (hitboxAtaque != null) hitboxAtaque.SetActive(false);
    }

    public void AnimEvent_AtirarProjetil()
    {
        if (currentState != EnemyState.Attacking) return;

        if (data.atiradorDeFogo && data.projetilFogoPrefab != null && pontoDisparoFogo != null)
        {
            Instantiate(data.projetilFogoPrefab, pontoDisparoFogo.position, transform.rotation);
        }
    }

    public void AnimEvent_FimDoAtaque()
    {
        if (currentState != EnemyState.Attacking) return;

        if (hitboxAtaque != null) hitboxAtaque.SetActive(false);
        EntrarEmRecovery(duracaoRecoveryNormal);
    }

    public void AnimEvent_IniciarSalto()
    {
        if (currentState != EnemyState.JumpAttack) return;
        eventoIniciarSaltoRecebido = true;
    }

    public void AnimEvent_FimDoJumpAttack()
    {
        if (currentState != EnemyState.JumpAttack) return;
        eventoFimJumpAttackRecebido = true;
    }

    public void ReceberAlertaDeGrupo(Transform alvo)
    {
        if (alvo == null) return;
        if (currentState == EnemyState.Dead || currentState == EnemyState.Stunned) return;
        if (currentState == EnemyState.Surround || currentState == EnemyState.Attacking || currentState == EnemyState.JumpAttack || currentState == EnemyState.Recovery) return;

        EntrarEmCombate(alvo, false, false);
    }

    public void ReceberDano(float dano, float forcaKnockback, Transform atacante)
    {
        if (currentState == EnemyState.Dead) return;

        CancelarCorrotinasDeAcao();
        if (hitboxAtaque != null) hitboxAtaque.SetActive(false);

        eventoIniciarSaltoRecebido = false;
        eventoFimJumpAttackRecebido = false;

        DevolverTokenSeNecessario();
        SetBoolAnimatorSeguro(paramIsRecovering, false);
        SetBoolAnimatorSeguro(paramIsStrafing, false);
        SetBoolAnimatorSeguro(paramIsGuarding, false);

        timerCooldownAtaque = data != null ? data.tempoEntreAtaques : 1.5f;
        vidaAtual -= dano;
        currentState = EnemyState.Stunned;

        Transform atacanteResolvido = DiretorDeCombate.Instancia != null
            ? DiretorDeCombate.Instancia.ResolverAlvoPersonagem(atacante)
            : atacante;

        if (atacanteResolvido != null)
        {
            playerTarget = atacanteResolvido;
            timerTravaAggroDano = tempoFocoEmQuemBateu;
        }

        if (agent != null && !agent.enabled)
        {
            if (rotinaQuedaSeguranca != null) StopCoroutine(rotinaQuedaSeguranca);
            rotinaQuedaSeguranca = StartCoroutine(GarantirRetornoAoNavMesh());
        }
        else if (agent != null && agent.isOnNavMesh)
        {
            RestaurarFisicaAposPulo();
            agent.isStopped = true;
            agent.velocity = Vector3.zero;
            agent.ResetPath();
        }

        if (anim != null) anim.SetTrigger("Hit");

        LegoExplosion efeitosLego = GetComponent<LegoExplosion>();
        if (efeitosLego != null) efeitosLego.PiscarVermelho();

        if (atacanteResolvido != null && alertaGrupoAoDetectar && DiretorDeCombate.Instancia != null)
        {
            DiretorDeCombate.Instancia.AlertarAliadosProximos(this, atacanteResolvido, raioAlertaGrupo);
        }

        if (rotinaKnockback != null) StopCoroutine(rotinaKnockback);
        if (atacante != null)
        {
            rotinaKnockback = StartCoroutine(EfeitoKnockback(atacante, forcaKnockback));
        }

        if (vidaAtual <= 0f)
        {
            Morrer();
        }
        else
        {
            if (rotinaStunAtual != null) StopCoroutine(rotinaStunAtual);
            rotinaStunAtual = StartCoroutine(RotinaImpacto(atacanteResolvido));
        }
    }

    private void RotinaSpawn()
    {
        velocidadeAnimAtual = 0f;
        AtualizarAnimadorLocomocao(0f, false, false, 0f);
        timerSpawn -= Time.deltaTime;

        if (engajarDiretoNoSpawn)
        {
            ProcurarJogador();
            if (currentState != EnemyState.Spawn) return;
        }

        if (timerSpawn <= 0f)
        {
            IniciarPatrulha();
        }
    }

    private void IniciarPatrulha()
    {
        currentState = EnemyState.Patrol;
        playerTarget = null;
        temporizadorSuspeita = 0f;
        tempoSemVerJogador = 0f;
        timerTravaAggroDano = 0f;
        timerHesitacaoToken = 0f;
        estaPausadoEmGuarda = false;
        isWaiting = false;
        avaliouTipoAtaqueComToken = false;
        decidiuPularComTokenAtual = false;

        SetBoolAnimatorSeguro(paramEmCombate, false);
        SetBoolAnimatorSeguro(paramIsGuarding, false);
        SetBoolAnimatorSeguro(paramIsStrafing, false);
        SetBoolAnimatorSeguro(paramIsRecovering, false);

        if (DiretorDeCombate.Instancia != null)
        {
            DiretorDeCombate.Instancia.RemoverDeCombate(this);
        }

        if (agent != null && agent.enabled && agent.isOnNavMesh)
        {
            agent.updateRotation = true;
            agent.speed = data.velocidadePatrulha;
            agent.isStopped = false;

            if (waypoints != null && waypoints.Length > 0 && waypoints[currentWaypointIndex] != null)
            {
                agent.SetDestination(waypoints[currentWaypointIndex].position);
            }
        }
    }

    private void RotinaPatrulha()
    {
        if (waypoints == null || waypoints.Length == 0 || isWaiting) return;

        Transform pontoAtual = waypoints[currentWaypointIndex];
        if (pontoAtual == null) return;

        agent.updateRotation = true;
        agent.speed = data.velocidadePatrulha;

        float limiteChegada = Mathf.Max(distanciaChegadaPatrulha, agent.stoppingDistance + 0.35f);
        float distPlanaPonto = DistanciaPlana(transform.position, pontoAtual.position);

        if (waypoints.Length == 1)
        {
            if (distPlanaPonto <= limiteChegada)
            {
                if (!agent.isStopped)
                {
                    agent.isStopped = true;
                    agent.ResetPath();
                    agent.velocity = Vector3.zero;
                }
                velocidadeAnimAtual = 0f;
                AtualizarAnimadorLocomocao(0f, false, false, 0f);
            }
            else if (!agent.hasPath)
            {
                agent.isStopped = false;
                agent.SetDestination(pontoAtual.position);
            }
            return;
        }

        if (!agent.hasPath && !agent.pathPending && distPlanaPonto > limiteChegada)
        {
            agent.isStopped = false;
            agent.SetDestination(pontoAtual.position);
            return;
        }

        bool chegouPeloNavMesh = !agent.pathPending && agent.hasPath && agent.remainingDistance <= limiteChegada;
        bool chegouPelaDistancia = distPlanaPonto <= limiteChegada;

        if (chegouPeloNavMesh || chegouPelaDistancia)
        {
            if (rotinaEsperaPatrulha != null) StopCoroutine(rotinaEsperaPatrulha);
            rotinaEsperaPatrulha = StartCoroutine(EsperarNoPonto());
        }
    }

    private IEnumerator EsperarNoPonto()
    {
        isWaiting = true;
        if (agent != null && agent.enabled && agent.isOnNavMesh)
        {
            agent.isStopped = true;
            agent.ResetPath();
            agent.velocity = Vector3.zero;
        }

        velocidadeAnimAtual = 0f;
        AtualizarAnimadorLocomocao(0f, false, false, 0f);

        yield return null;

        if (data.olharAoRedorNoPonto && anim != null && currentState == EnemyState.Patrol)
        {
            anim.SetTrigger("LookAround");
        }

        yield return new WaitForSeconds(data.tempoDeEsperaNoPonto);

        if (currentState == EnemyState.Patrol && waypoints != null && waypoints.Length > 0)
        {
            currentWaypointIndex = (currentWaypointIndex + 1) % waypoints.Length;
            if (waypoints[currentWaypointIndex] != null && agent != null && agent.enabled && agent.isOnNavMesh)
            {
                if (anim != null && PossuiParametroAnimator("LookAround"))
                {
                    anim.ResetTrigger("LookAround");
                }
                agent.isStopped = false;
                agent.SetDestination(waypoints[currentWaypointIndex].position);
            }
        }

        isWaiting = false;
        rotinaEsperaPatrulha = null;
    }

    private void ProcurarJogador()
    {
        vendoJogadorAgora = false;
        Vector3 origemVisao = ObterOrigemVisao();
        Vector3 direcaoOlhar = ObterDirecaoOlhar();

        float raioBuscaMax = Mathf.Max(data.raioSuspeita, Mathf.Max(data.raioVisao, raioPercepcao360));
        Collider[] hits = Physics.OverlapSphere(origemVisao, raioBuscaMax, playerLayer);

        if (hits.Length == 0) return;

        System.Array.Sort(hits, (a, b) =>
        {
            float da = a != null ? Vector3.SqrMagnitude(a.transform.position - origemVisao) : Mathf.Infinity;
            float db = b != null ? Vector3.SqrMagnitude(b.transform.position - origemVisao) : Mathf.Infinity;
            return da.CompareTo(db);
        });

        Transform alvoSuspeito = null;
        float anguloVisaoEfetivo = Mathf.Max(data.anguloVisao, anguloVisaoFrontalMinimo);

        for (int i = 0; i < hits.Length; i++)
        {
            if (hits[i] == null) continue;

            Transform candidato = DiretorDeCombate.Instancia != null
                ? DiretorDeCombate.Instancia.ResolverAlvoPersonagem(hits[i].transform)
                : hits[i].transform;

            if (candidato == null) continue;

            Vector3 pontoAlvo = candidato.position + Vector3.up * 1.0f;
            Vector3 vetorParaAlvo = pontoAlvo - origemVisao;
            float distancia = vetorParaAlvo.magnitude;

            if (distancia < 0.05f)
            {
                EntrarEmCombate(candidato, alertaGrupoAoDetectar, false);
                return;
            }

            Vector3 direcaoParaAlvo = vetorParaAlvo / distancia;
            bool linhaVisaoLivre = !Physics.Raycast(origemVisao, direcaoParaAlvo, distancia, obstacleLayer, QueryTriggerInteraction.Ignore);
            if (!linhaVisaoLivre) continue;

            if (distancia <= raioPercepcao360)
            {
                EntrarEmCombate(candidato, alertaGrupoAoDetectar, false);
                return;
            }

            float anguloParaAlvo = Vector3.Angle(direcaoOlhar, direcaoParaAlvo);

            if (distancia <= data.raioVisao && anguloParaAlvo <= anguloVisaoEfetivo * 0.5f)
            {
                EntrarEmCombate(candidato, alertaGrupoAoDetectar, false);
                return;
            }

            if (alvoSuspeito == null && distancia <= data.raioSuspeita && anguloParaAlvo <= Mathf.Max(data.anguloSuspeita, anguloVisaoEfetivo) * 0.5f)
            {
                alvoSuspeito = candidato;
            }
        }

        if (alvoSuspeito != null)
        {
            vendoJogadorAgora = true;
            playerTarget = alvoSuspeito;

            if (currentState == EnemyState.Patrol || currentState == EnemyState.Spawn)
            {
                CancelarEsperaPatrulha();
                currentState = EnemyState.Suspicious;
                agent.isStopped = true;
                agent.ResetPath();
                agent.velocity = Vector3.zero;
                velocidadeAnimAtual = 0f;
                AtualizarAnimadorLocomocao(0f, false, false, 0f);
                if (anim != null) anim.SetTrigger("LookAround");
            }
        }
    }

    private void RotinaSuspeita()
    {
        if (vendoJogadorAgora && playerTarget != null)
        {
            OlharParaAlvo(playerTarget, velocidadeRotacaoCombate * 0.6f);
            tempoSemVerJogador = 0f;
            temporizadorSuspeita += Time.deltaTime;
            if (temporizadorSuspeita >= data.tempoParaDescobrir)
            {
                EntrarEmCombate(playerTarget, alertaGrupoAoDetectar, false);
            }
        }
        else
        {
            tempoSemVerJogador += Time.deltaTime;
            if (tempoSemVerJogador >= 1.5f)
            {
                IniciarPatrulha();
            }
        }
    }

    private void EntrarEmCombate(Transform alvo, bool alertarAliados, bool forcarAlvo)
    {
        if (alvo == null || currentState == EnemyState.Dead) return;

        CancelarEsperaPatrulha();
        currentState = EnemyState.Surround;
        temporizadorSuspeita = 0f;
        tempoSemVerJogador = 0f;
        estaPausadoEmGuarda = false;
        avaliouTipoAtaqueComToken = false;
        decidiuPularComTokenAtual = false;

        if (anim != null && PossuiParametroAnimator("LookAround"))
        {
            anim.ResetTrigger("LookAround");
        }
        SetBoolAnimatorSeguro(paramEmCombate, true);
        SetBoolAnimatorSeguro(paramIsRecovering, false);

        if (DiretorDeCombate.Instancia != null)
        {
            playerTarget = DiretorDeCombate.Instancia.RegistrarEmCombate(this, alvo, forcarAlvo);
            if (alertarAliados)
            {
                DiretorDeCombate.Instancia.AlertarAliadosProximos(this, alvo, raioAlertaGrupo);
            }
        }
        else
        {
            playerTarget = alvo;
        }

        if (agent != null && agent.enabled && agent.isOnNavMesh)
        {
            agent.isStopped = false;
            agent.speed = data.velocidadePerseguicao;
        }
    }

    private void RotinaCerco()
    {
        if (DiretorDeCombate.Instancia != null && timerTravaAggroDano <= 0f)
        {
            Transform alvoDiretor = DiretorDeCombate.Instancia.ObterAlvoDoInimigo(this);
            if (alvoDiretor != null) playerTarget = alvoDiretor;
        }

        if (playerTarget == null || !playerTarget.gameObject.activeInHierarchy)
        {
            if (DiretorDeCombate.Instancia != null)
            {
                playerTarget = DiretorDeCombate.Instancia.RegistrarEmCombate(this, null, false);
            }

            if (playerTarget == null)
            {
                IniciarPatrulha();
                return;
            }
        }

        float distanciaPlanaPlayer = DistanciaPlana(transform.position, playerTarget.position);

        if (distanciaPlanaPlayer > data.raioFuga)
        {
            IniciarPatrulha();
            return;
        }

        bool temToken = DiretorDeCombate.Instancia != null
            ? DiretorDeCombate.Instancia.PossuiToken(this)
            : timerCooldownAtaque <= 0f;

        if (!temToken && timerCooldownAtaque <= 0f && DiretorDeCombate.Instancia != null)
        {
            if (DiretorDeCombate.Instancia.SolicitarTokenDeAtaque(this))
            {
                temToken = true;
                timerHesitacaoToken = forcarApenasJumpAttack
                    ? 0.2f
                    : Random.Range(tempoHesitacaoTokenMin, Mathf.Max(tempoHesitacaoTokenMin, tempoHesitacaoTokenMax));
                timerAproximacaoToken = tempoMaximoAproximacaoComToken + timerHesitacaoToken;
                avaliouTipoAtaqueComToken = false;
                decidiuPularComTokenAtual = false;
            }
        }

        if (temToken)
        {
            ExecutarAproximacaoParaAtaque(distanciaPlanaPlayer);
            return;
        }

        ExecutarPosicionamentoEmOrbita(distanciaPlanaPlayer, false);
    }

    private void ExecutarAproximacaoParaAtaque(float distanciaPlanaPlayer)
    {
        if (DiretorDeCombate.Instancia != null)
        {
            timerAproximacaoToken -= Time.deltaTime;
            if (timerAproximacaoToken <= 0f)
            {
                DevolverTokenSeNecessario();
                avaliouTipoAtaqueComToken = false;
                decidiuPularComTokenAtual = false;
                return;
            }
        }

        if (timerHesitacaoToken > 0f)
        {
            timerHesitacaoToken -= Time.deltaTime;
            ExecutarPosicionamentoEmOrbita(distanciaPlanaPlayer, true);
            return;
        }

        SetBoolAnimatorSeguro(paramIsStrafing, false);
        SetBoolAnimatorSeguro(paramIsGuarding, false);

        if (forcarApenasJumpAttack && !data.atiradorDeFogo)
        {
            if (distanciaPlanaPlayer <= distanciaMaximaJumpAttack)
            {
                IniciarJumpAttack();
                return;
            }

            agent.updateRotation = false;
            agent.speed = data.velocidadePerseguicao;
            agent.isStopped = false;
            agent.SetDestination(playerTarget.position);

            OlharParaAlvo(playerTarget, velocidadeRotacaoCombate);
            AtualizarAnimadorLocomocao(agent.velocity.magnitude, false, false, 0f);
            return;
        }

        if (!avaliouTipoAtaqueComToken)
        {
            avaliouTipoAtaqueComToken = true;
            bool podePular = !data.atiradorDeFogo
                && habilitarJumpAttack
                && timerCooldownJump <= 0f
                && distanciaPlanaPlayer >= distanciaMinimaJumpAttack
                && distanciaPlanaPlayer <= distanciaMaximaJumpAttack;

            decidiuPularComTokenAtual = podePular && Random.value <= chanceJumpAttack;
        }

        if (decidiuPularComTokenAtual && distanciaPlanaPlayer >= distanciaMinimaJumpAttack && distanciaPlanaPlayer <= distanciaMaximaJumpAttack)
        {
            IniciarJumpAttack();
            return;
        }

        float distanciaAtaque = data.atiradorDeFogo ? data.distanciaAtaqueFogo : data.distanciaAtaqueMelee;

        if (distanciaPlanaPlayer <= distanciaAtaque)
        {
            IniciarAtaqueNormal();
            return;
        }

        agent.updateRotation = false;
        agent.speed = data.velocidadePerseguicao;
        agent.isStopped = false;
        agent.SetDestination(playerTarget.position);

        OlharParaAlvo(playerTarget, velocidadeRotacaoCombate);
        AtualizarAnimadorLocomocao(agent.velocity.magnitude, false, false, 0f);
    }

    private void ExecutarPosicionamentoEmOrbita(float distanciaPlanaPlayer, bool estudandoParaAtacar)
    {
        timerTrocaOrbita -= Time.deltaTime;
        if (timerTrocaOrbita <= 0f)
        {
            direcaoOrbita *= -1f;
            timerTrocaOrbita = Random.Range(tempoTrocaDirecaoOrbita * 0.7f, tempoTrocaDirecaoOrbita * 1.3f);
        }

        if (estaPausadoEmGuarda)
        {
            timerDuracaoPausaGuarda -= Time.deltaTime;
            if (timerDuracaoPausaGuarda <= 0f)
            {
                estaPausadoEmGuarda = false;
                timerProximaPausaGuarda = Random.Range(intervaloEntrePausasGuarda * 0.7f, intervaloEntrePausasGuarda * 1.3f);
            }
        }
        else
        {
            timerProximaPausaGuarda -= Time.deltaTime;
            if (timerProximaPausaGuarda <= 0f)
            {
                estaPausadoEmGuarda = true;
                timerDuracaoPausaGuarda = Random.Range(tempoPausaEmGuardaMin, Mathf.Max(tempoPausaEmGuardaMin, tempoPausaEmGuardaMax));
            }
        }

        float velocidadeAngularEfetiva = estaPausadoEmGuarda
            ? 0f
            : (estudandoParaAtacar ? velocidadeAngularOrbita * 0.55f : velocidadeAngularOrbita);

        float respiracao = Mathf.Sin((Time.time + faseRadialAleatoria) * velocidadeRespiracaoRadial);
        float deslocamentoRadial = respiracao * amplitudePassoRadial;
        if (!estudandoParaAtacar)
        {
            deslocamentoRadial += amplitudePassoRadial * 0.25f;
        }

        Vector3 destinoOrbita = playerTarget.position;
        bool pontoBloqueado = false;

        if (DiretorDeCombate.Instancia != null)
        {
            destinoOrbita = DiretorDeCombate.Instancia.AtualizarEObterPontoOrbita(
                this,
                direcaoOrbita,
                velocidadeAngularEfetiva,
                deslocamentoRadial,
                data.atiradorDeFogo,
                Time.deltaTime,
                out pontoBloqueado
            );
        }

        if (pontoBloqueado)
        {
            direcaoOrbita *= -1f;
            estaPausadoEmGuarda = false;
            timerTrocaOrbita = Random.Range(tempoTrocaDirecaoOrbita * 0.6f, tempoTrocaDirecaoOrbita * 1.2f);
        }

        float raioBase = DiretorDeCombate.Instancia != null
            ? DiretorDeCombate.Instancia.ObterRaioCerco(data.atiradorDeFogo)
            : 10f;

        bool emZonaDeGuarda = distanciaPlanaPlayer <= (raioBase + margemDistanciaParaEncararPlayer);

        agent.isStopped = false;
        agent.speed = emZonaDeGuarda
            ? data.velocidadePerseguicao * multiplicadorVelocidadeOrbita
            : data.velocidadePerseguicao;
        agent.updateRotation = !emZonaDeGuarda;
        agent.SetDestination(destinoOrbita);

        if (emZonaDeGuarda)
        {
            OlharParaAlvo(playerTarget, velocidadeRotacaoCombate);
            Vector3 velLocal = transform.InverseTransformDirection(agent.velocity);
            float velRef = Mathf.Max(0.1f, agent.speed);
            float strafeNorm = Mathf.Clamp(velLocal.x / velRef, -1f, 1f);
            bool andandoNaOrbita = agent.velocity.sqrMagnitude > 0.08f;
            AtualizarAnimadorLocomocao(agent.velocity.magnitude, true, andandoNaOrbita, strafeNorm);
        }
        else
        {
            AtualizarAnimadorLocomocao(agent.velocity.magnitude, false, false, 0f);
        }
    }

    private void IniciarAtaqueNormal()
    {
        currentState = EnemyState.Attacking;
        timerSegurancaAtaque = duracaoMaximaAtaqueSeguranca;
        avaliouTipoAtaqueComToken = false;
        decidiuPularComTokenAtual = false;

        agent.isStopped = true;
        agent.velocity = Vector3.zero;
        agent.updateRotation = false;

        SetBoolAnimatorSeguro(paramIsGuarding, false);
        SetBoolAnimatorSeguro(paramIsStrafing, false);

        if (anim != null)
        {
            if (data.atiradorDeFogo)
            {
                anim.SetTrigger("AttackRanged");
            }
            else
            {
                anim.SetTrigger("AttackMelee");
            }
        }
    }

    private void IniciarJumpAttack()
    {
        currentState = EnemyState.JumpAttack;
        avaliouTipoAtaqueComToken = false;
        decidiuPularComTokenAtual = false;
        eventoIniciarSaltoRecebido = false;
        eventoFimJumpAttackRecebido = false;
        timerCooldownJump = forcarApenasJumpAttack ? 0f : cooldownJumpAttack;

        SetBoolAnimatorSeguro(paramIsGuarding, false);
        SetBoolAnimatorSeguro(paramIsStrafing, false);
        ResetTriggerAnimatorSeguro(paramJumpPrep);
        ResetTriggerAnimatorSeguro(paramJumpAttack);
        ResetTriggerAnimatorSeguro(paramJumpLand);

        if (rotinaJumpAttack != null) StopCoroutine(rotinaJumpAttack);
        rotinaJumpAttack = StartCoroutine(RotinaJumpAttack());
    }

    private IEnumerator RotinaJumpAttack()
    {
        if (agent != null && agent.enabled && agent.isOnNavMesh)
        {
            agent.isStopped = true;
            agent.velocity = Vector3.zero;
            agent.ResetPath();
            agent.updateRotation = false;
        }

        SetTriggerAnimatorSeguro(paramJumpPrep);

        float timerPrep = 0f;
        float limitePrep = usarAnimationEventsNoPulo ? Mathf.Max(0.2f, tempoMaximoPrepSeguranca) : Mathf.Max(0.1f, tempoTelegrafiaPulo);

        while (timerPrep < limitePrep)
        {
            if (currentState != EnemyState.JumpAttack) yield break;
            if (usarAnimationEventsNoPulo && eventoIniciarSaltoRecebido) break;

            timerPrep += Time.deltaTime;
            OlharParaAlvo(playerTarget, velocidadeRotacaoCombate * 1.5f);
            yield return null;
        }

        if (playerTarget == null || currentState != EnemyState.JumpAttack)
        {
            FinalizarJumpAttackParaRecovery();
            yield break;
        }

        Vector3 posInicio = transform.position;
        Vector3 posPouso = CalcularPontoDePousoJumpAttack(posInicio, playerTarget.position);

        if (agent != null) agent.enabled = false;
        DesativarFisicaParaPulo();

        SetTriggerAnimatorSeguro(paramJumpAttack);

        float timerVoo = 0f;
        float duracao = Mathf.Max(0.2f, duracaoVooPulo);
        bool animPousoDisparada = false;

        while (timerVoo < duracao)
        {
            if (currentState != EnemyState.JumpAttack) yield break;

            timerVoo += Time.deltaTime;
            float t = Mathf.Clamp01(timerVoo / duracao);

            Vector3 posHorizontal = Vector3.Lerp(posInicio, posPouso, t);
            float arcoY = Mathf.Sin(t * Mathf.PI) * alturaArcoPulo;
            transform.position = new Vector3(posHorizontal.x, posHorizontal.y + arcoY, posHorizontal.z);

            Vector3 dirOlhar = posPouso - posInicio;
            dirOlhar.y = 0f;
            if (dirOlhar.sqrMagnitude > 0.001f)
            {
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(dirOlhar.normalized), 12f * Time.deltaTime);
            }

            if (!animPousoDisparada && t >= momentoDispararAnimPouso)
            {
                animPousoDisparada = true;
                DispararAnimacaoPouso();
            }

            yield return null;
        }

        transform.position = posPouso;
        RestaurarFisicaAposPulo();

        if (agent != null)
        {
            agent.enabled = true;
            if (NavMesh.SamplePosition(posPouso, out NavMeshHit hitFinal, 6f, NavMesh.AllAreas))
            {
                agent.Warp(hitFinal.position);
            }
            else
            {
                agent.Warp(posPouso);
            }
            agent.isStopped = true;
            agent.velocity = Vector3.zero;
        }

        if (!animPousoDisparada)
        {
            DispararAnimacaoPouso();
        }

        bool hitboxAutoLigada = false;
        if (ativarHitboxAutomaticaAoPousar && hitboxAtaque != null)
        {
            hitboxAtaque.SetActive(true);
            hitboxAutoLigada = true;
        }

        float timerPouso = 0f;
        float limitePouso = usarAnimationEventsNoPulo
            ? Mathf.Max(duracaoHitboxAterrissagem, tempoMaximoPousoSeguranca)
            : Mathf.Max(0.15f, duracaoHitboxAterrissagem);

        while (timerPouso < limitePouso)
        {
            if (currentState != EnemyState.JumpAttack) yield break;

            timerPouso += Time.deltaTime;

            if (hitboxAutoLigada && timerPouso >= duracaoHitboxAterrissagem)
            {
                if (hitboxAtaque != null) hitboxAtaque.SetActive(false);
                hitboxAutoLigada = false;
            }

            if (usarAnimationEventsNoPulo && eventoFimJumpAttackRecebido) break;

            yield return null;
        }

        if (hitboxAtaque != null) hitboxAtaque.SetActive(false);

        rotinaJumpAttack = null;
        FinalizarJumpAttackParaRecovery();
    }

    private void DispararAnimacaoPouso()
    {
        if (PossuiParametroAnimator(paramJumpLand))
        {
            anim.SetTrigger(paramJumpLand);
        }
        else if (anim != null)
        {
            anim.SetTrigger("AttackMelee");
        }
    }

    private Vector3 CalcularPontoDePousoJumpAttack(Vector3 origem, Vector3 posAlvo)
    {
        Vector3 vetorPlano = posAlvo - origem;
        vetorPlano.y = 0f;
        float distPlano = vetorPlano.magnitude;
        Vector3 dir = distPlano > 0.01f ? vetorPlano / distPlano : transform.forward;

        float distPulo = Mathf.Clamp(distPlano - distanciaParadaAntesDoPlayerNoPulo, 0.5f, distanciaMaximaJumpAttack);

        Vector3 origemRay = origem + Vector3.up * 1.2f;
        if (Physics.Raycast(origemRay, dir, out RaycastHit hitObstaculo, distPulo, obstacleLayer, QueryTriggerInteraction.Ignore))
        {
            distPulo = Mathf.Max(0.5f, hitObstaculo.distance - 0.8f);
        }

        Vector3 destinoBruto = origem + (dir * distPulo);
        destinoBruto.y = posAlvo.y;

        if (NavMesh.SamplePosition(destinoBruto, out NavMeshHit hitNav, 8.0f, NavMesh.AllAreas))
        {
            return hitNav.position;
        }

        if (NavMesh.SamplePosition(origem, out NavMeshHit hitOrigem, 6.0f, NavMesh.AllAreas))
        {
            return hitOrigem.position;
        }

        return origem;
    }

    private void FinalizarJumpAttackParaRecovery()
    {
        if (hitboxAtaque != null) hitboxAtaque.SetActive(false);
        RestaurarFisicaAposPulo();
        EntrarEmRecovery(duracaoRecoveryJumpAttack);
    }

    private void EntrarEmRecovery(float duracao)
    {
        currentState = EnemyState.Recovery;
        timerRecovery = duracao;

        DevolverTokenSeNecessario();
        SetBoolAnimatorSeguro(paramIsRecovering, true);

        if (agent != null && agent.enabled && agent.isOnNavMesh)
        {
            agent.isStopped = true;
            agent.velocity = Vector3.zero;
            agent.updateRotation = false;
        }
    }

    private void RotinaRecovery()
    {
        timerRecovery -= Time.deltaTime;
        if (timerRecovery <= 0f)
        {
            SetBoolAnimatorSeguro(paramIsRecovering, false);
            timerCooldownAtaque = data.tempoEntreAtaques;
            currentState = EnemyState.Surround;

            if (agent != null && agent.enabled && agent.isOnNavMesh)
            {
                agent.isStopped = false;
            }
        }
    }

    private IEnumerator GarantirRetornoAoNavMesh()
    {
        Vector3 posAlvo = transform.position;
        if (NavMesh.SamplePosition(transform.position, out NavMeshHit hitChao, 12f, NavMesh.AllAreas))
        {
            posAlvo = hitChao.position;
        }

        Vector3 inicio = transform.position;
        float duracaoQueda = 0.2f;
        float timer = 0f;

        while (timer < duracaoQueda)
        {
            timer += Time.deltaTime;
            transform.position = Vector3.Lerp(inicio, posAlvo, timer / duracaoQueda);
            yield return null;
        }

        transform.position = posAlvo;
        RestaurarFisicaAposPulo();

        if (agent != null && currentState != EnemyState.Dead)
        {
            agent.enabled = true;
            agent.Warp(posAlvo);
            agent.isStopped = true;
            agent.velocity = Vector3.zero;
        }

        rotinaQuedaSeguranca = null;
    }

    private IEnumerator EfeitoKnockback(Transform atacante, float forca)
    {
        float tempoDoDeslize = 0.2f;
        float timer = 0f;
        Vector3 direcaoEmpurrao = transform.position - atacante.position;
        direcaoEmpurrao.y = 0f;
        direcaoEmpurrao = direcaoEmpurrao.sqrMagnitude > 0.001f ? direcaoEmpurrao.normalized : -transform.forward;

        while (timer < tempoDoDeslize)
        {
            if (agent != null && agent.enabled && agent.isOnNavMesh)
            {
                agent.Move(direcaoEmpurrao * (forca * Time.deltaTime / tempoDoDeslize));
            }
            timer += Time.deltaTime;
            yield return null;
        }
    }

    private IEnumerator RotinaImpacto(Transform atacante)
    {
        yield return new WaitForSeconds(data.tempoStunDano);

        if (currentState != EnemyState.Dead)
        {
            Transform novoAlvo = atacante != null ? atacante : playerTarget;
            if (novoAlvo == null && DiretorDeCombate.Instancia != null)
            {
                novoAlvo = DiretorDeCombate.Instancia.ObterLiderControlado();
            }

            if (novoAlvo != null)
            {
                EntrarEmCombate(novoAlvo, false, atacante != null);
            }
            else
            {
                IniciarPatrulha();
            }
        }

        rotinaStunAtual = null;
    }

    private void Morrer()
    {
        CancelarCorrotinasDeAcao();
        RestaurarFisicaAposPulo();
        if (hitboxAtaque != null) hitboxAtaque.SetActive(false);

        currentState = EnemyState.Dead;

        if (DiretorDeCombate.Instancia != null)
        {
            DiretorDeCombate.Instancia.RemoverDeCombate(this);
        }

        if (agent != null)
        {
            if (agent.enabled && agent.isOnNavMesh) agent.isStopped = true;
            agent.enabled = false;
        }

        if (anim != null) anim.enabled = false;

        Collider colPrincipal = GetComponent<Collider>();
        if (colPrincipal != null) colPrincipal.enabled = false;

        LegoExplosion explosao = GetComponent<LegoExplosion>();
        if (explosao != null)
        {
            explosao.Explodir();
        }
        else
        {
            Destroy(gameObject);
        }
    }

    private void DesativarFisicaParaPulo()
    {
        if (rb == null || modificouRigidbodyNoPulo) return;

        rbEraKinematicOriginal = rb.isKinematic;
        if (!rb.isKinematic)
        {
            rb.linearVelocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
        }
        rb.isKinematic = true;
        modificouRigidbodyNoPulo = true;
    }

    private void RestaurarFisicaAposPulo()
    {
        if (rb == null || !modificouRigidbodyNoPulo) return;

        rb.isKinematic = rbEraKinematicOriginal;
        if (!rb.isKinematic)
        {
            rb.linearVelocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
        }
        modificouRigidbodyNoPulo = false;
    }

    private void DevolverTokenSeNecessario()
    {
        if (DiretorDeCombate.Instancia != null)
        {
            DiretorDeCombate.Instancia.DevolverTokenDeAtaque(this);
        }
    }

    private void CancelarEsperaPatrulha()
    {
        if (rotinaEsperaPatrulha != null)
        {
            StopCoroutine(rotinaEsperaPatrulha);
            rotinaEsperaPatrulha = null;
        }
        isWaiting = false;
    }

    private void CancelarCorrotinasDeAcao()
    {
        CancelarEsperaPatrulha();
        if (rotinaJumpAttack != null)
        {
            StopCoroutine(rotinaJumpAttack);
            rotinaJumpAttack = null;
        }
    }

    private void IgnorarColisaoComJogadores()
    {
        Collider meuCollider = GetComponent<Collider>();
        if (meuCollider == null) return;

        GameObject[] players = GameObject.FindGameObjectsWithTag("Player");
        for (int i = 0; i < players.Length; i++)
        {
            if (players[i] == null) continue;
            Collider colPlayer = players[i].GetComponent<Collider>();
            if (colPlayer != null)
            {
                Physics.IgnoreCollision(meuCollider, colPlayer, true);
            }
        }
    }

    private void OlharParaAlvo(Transform alvo, float velocidade)
    {
        if (alvo == null) return;
        Vector3 dir = alvo.position - transform.position;
        dir.y = 0f;
        if (dir.sqrMagnitude > 0.001f)
        {
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(dir.normalized), velocidade * Time.deltaTime);
        }
    }

    private float DistanciaPlana(Vector3 a, Vector3 b)
    {
        float dx = a.x - b.x;
        float dz = a.z - b.z;
        return Mathf.Sqrt(dx * dx + dz * dz);
    }

    private Vector3 ObterOrigemVisao()
    {
        return pontoDaCabeca != null ? pontoDaCabeca.position : transform.position + Vector3.up * 1.5f;
    }

    private Vector3 ObterDirecaoOlhar()
    {
        return pontoDaCabeca != null ? pontoDaCabeca.forward : transform.forward;
    }

    private void MapearParametrosAnimator()
    {
        parametrosAnimator.Clear();
        if (anim == null || anim.runtimeAnimatorController == null) return;

        AnimatorControllerParameter[] lista = anim.parameters;
        for (int i = 0; i < lista.Length; i++)
        {
            parametrosAnimator.Add(lista[i].name);
        }
    }

    private bool PossuiParametroAnimator(string nome)
    {
        return anim != null && !string.IsNullOrEmpty(nome) && parametrosAnimator.Contains(nome);
    }

    private void AtualizarAnimadorLocomocao(float velocidadeAlvo, bool emGuarda, bool strafing, float strafeX)
    {
        if (anim == null) return;

        velocidadeAnimAtual = Mathf.Lerp(velocidadeAnimAtual, velocidadeAlvo, suavizacaoSpeedAnimator * Time.deltaTime);
        if (velocidadeAnimAtual < 0.05f && velocidadeAlvo < 0.05f) velocidadeAnimAtual = 0f;

        anim.SetFloat("Speed", velocidadeAnimAtual);
        SetBoolAnimatorSeguro(paramIsGuarding, emGuarda);
        SetBoolAnimatorSeguro(paramIsStrafing, strafing);
        if (PossuiParametroAnimator(paramStrafeX))
        {
            anim.SetFloat(paramStrafeX, strafeX);
        }
    }

    private void SetBoolAnimatorSeguro(string nome, bool valor)
    {
        if (PossuiParametroAnimator(nome))
        {
            anim.SetBool(nome, valor);
        }
    }

    private void SetTriggerAnimatorSeguro(string nome)
    {
        if (PossuiParametroAnimator(nome))
        {
            anim.SetTrigger(nome);
        }
    }

    private void ResetTriggerAnimatorSeguro(string nome)
    {
        if (PossuiParametroAnimator(nome))
        {
            anim.ResetTrigger(nome);
        }
    }

    void OnDrawGizmos()
    {
        if (!mostrarGizmos || data == null) return;

        Vector3 origemVisao = ObterOrigemVisao();
        Vector3 direcaoOlhar = ObterDirecaoOlhar();

        Gizmos.color = new Color(0f, 1f, 1f, 0.45f);
        Gizmos.DrawWireSphere(transform.position, raioPercepcao360);

        float anguloVisaoEfetivo = Mathf.Max(data.anguloVisao, anguloVisaoFrontalMinimo);
        Gizmos.color = Color.red;
        Vector3 limiteEsqVisao = Quaternion.Euler(0f, -anguloVisaoEfetivo * 0.5f, 0f) * direcaoOlhar;
        Vector3 limiteDirVisao = Quaternion.Euler(0f, anguloVisaoEfetivo * 0.5f, 0f) * direcaoOlhar;
        Gizmos.DrawRay(origemVisao, limiteEsqVisao * data.raioVisao);
        Gizmos.DrawRay(origemVisao, limiteDirVisao * data.raioVisao);

        Gizmos.color = new Color(1f, 0.92f, 0.016f, 0.35f);
        Gizmos.DrawWireSphere(origemVisao, data.raioSuspeita);

        if (waypoints != null && waypoints.Length > 0)
        {
            Gizmos.color = Color.green;
            for (int i = 0; i < waypoints.Length; i++)
            {
                if (waypoints[i] == null) continue;
                Gizmos.DrawSphere(waypoints[i].position, 0.2f);
                int nextIndex = (i + 1) % waypoints.Length;
                if (waypoints[nextIndex] != null)
                {
                    Gizmos.DrawLine(waypoints[i].position, waypoints[nextIndex].position);
                }
            }
        }
    }

    void OnDrawGizmosSelected()
    {
        if (!mostrarGizmos || data == null) return;

        if (alertaGrupoAoDetectar)
        {
            Gizmos.color = new Color(1f, 0.78f, 0.1f, 0.55f);
            Gizmos.DrawWireSphere(transform.position, raioAlertaGrupo);
        }

        Gizmos.color = new Color(1f, 1f, 1f, 0.25f);
        Gizmos.DrawWireSphere(transform.position, data.raioFuga);

        float distanciaAtaque = data.atiradorDeFogo ? data.distanciaAtaqueFogo : data.distanciaAtaqueMelee;
        Gizmos.color = Color.magenta;
        Gizmos.DrawWireSphere(transform.position, distanciaAtaque);

        if (!data.atiradorDeFogo && (habilitarJumpAttack || forcarApenasJumpAttack))
        {
            Gizmos.color = new Color(1f, 0.45f, 0f, 0.65f);
            Gizmos.DrawWireSphere(transform.position, distanciaMinimaJumpAttack);
            Gizmos.DrawWireSphere(transform.position, distanciaMaximaJumpAttack);

            Vector3 inicioArco = transform.position;
            Vector3 fimArco = transform.position + transform.forward * distanciaMaximaJumpAttack;
            int passos = Mathf.Max(6, segmentosArcoGizmo);

            Gizmos.color = new Color(1f, 0.65f, 0f, 0.95f);
            Vector3 pontoAnterior = inicioArco;

            for (int i = 1; i <= passos; i++)
            {
                float t = (float)i / passos;
                Vector3 pontoAtual = Vector3.Lerp(inicioArco, fimArco, t);
                pontoAtual.y += Mathf.Sin(t * Mathf.PI) * alturaArcoPulo;
                Gizmos.DrawLine(pontoAnterior, pontoAtual);
                pontoAnterior = pontoAtual;
            }
        }
    }
}