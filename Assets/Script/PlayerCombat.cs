using UnityEngine;
using UnityEngine.InputSystem;
using System.Collections;

public class PlayerCombat : MonoBehaviour
{
    [Header("Banco de Dados")]
    public AvatarCombatData data;

    [Header("Controles")]
    public InputActionReference controleAtacar;

    [Header("Configurações de Combo")]
    public int maxPassosCombo = 4;
    [Range(0.7f, 0.98f)]
    public float porcentagemFimAnimacao = 0.88f;
    public float tempoSegurancaAtaque = 1.5f;

    [Header("Alinhamento e Avanço de Ataque")]
    [SerializeField] private float multiplicadorAvancoComLockOn = 1.0f;
    [SerializeField] private float margemSobreposicaoCentro = 0.35f;
    [SerializeField] private bool buscarInimigoProximoSemLockOn = true;
    [SerializeField] private float alcanceAutoMiraMeleeSemLock = 6.5f;
    [SerializeField, Range(15f, 120f)] private float anguloMaximoAutoMiraSemLock = 80f;
    [SerializeField] private bool mostrarGizmoCombate = false;

    [Header("Estado do Combate")]
    public int comboStep = 0;
    public bool isAttacking = false;

    [Header("Hitboxes")]
    public GameObject hitboxSoco;

    [Header("Estado Avatar (Exclusivo Aang)")]
    [SerializeField] private bool habilitarSistemaEstadoAvatar = false;
    [SerializeField] private bool estadoAvatarAtivo = false;
    [SerializeField] private MonoBehaviour[] scriptsDobrasEstadoAvatar;
    [SerializeField] private GameObject[] objetosVisuaisEstadoAvatar;
    [SerializeField] private GameObject[] uisParaEsconderSemEstadoAvatar;

    [Header("Dobra de Água (Exclusivo Katara)")]
    public bool usarDobraAgua = false;
    public bool mostrarGizmoAgua = false;
    public Transform pontoAguaDireita;
    public Transform pontoAguaEsquerda;
    public Transform pontoAguaMeio;
    public ProjetilAguaKatara prefabProjetilAgua;
    public BolaAguaKatara prefabBolaAgua;
    public GameObject vfxSplashChao;
    public GameObject vfxWaterExplosion;
    public GameObject vfxWaterHit;
    public float alcanceMaximoAgua = 6f;
    public float distanciaNascimentoAtras = 0.7f;
    public LayerMask layerInimigos;

    [Header("Referências")]
    public PlayerMovement scriptMovimento;
    public PlayerAnimator scriptAnimador;
    public IdentidadePersonagem identidade;

    [HideInInspector] public bool inputFakeAtaque = false;

    private float comboTimer = 0f;
    private float tempoDecorridoAtaque = 0f;
    private bool entrouNoEstadoDeAtaque = false;
    private bool inputBuffer = false;
    private bool estaEmDash = false;
    private Rigidbody rb;
    private Coroutine rotinaImpulso;
    private BolaAguaKatara bolaAguaAtiva;
    private Transform alvoAtaqueAtual;
    private Transform alvoExternoIA;

    public Transform AlvoAtaqueAtual => EhAlvoValido(alvoAtaqueAtual) ? alvoAtaqueAtual : null;
    public bool EstadoAvatarAtivo => habilitarSistemaEstadoAvatar && estadoAvatarAtivo;

    void Start()
    {
        rb = GetComponent<Rigidbody>();
        if (identidade == null) identidade = GetComponent<IdentidadePersonagem>();
        if (scriptMovimento == null) scriptMovimento = GetComponent<PlayerMovement>();
        if (scriptAnimador == null) scriptAnimador = GetComponent<PlayerAnimator>();
        if (hitboxSoco != null) hitboxSoco.SetActive(false);

        AplicarEstadoAvatar(true);
    }

    void OnEnable()
    {
        if (controleAtacar != null) controleAtacar.action.Enable();
    }

    void OnDisable()
    {
        if (controleAtacar != null) controleAtacar.action.Disable();
    }

    void OnValidate()
    {
        if (Application.isPlaying)
        {
            AplicarEstadoAvatar(false);
        }
    }

    public void DefinirEstadoAvatar(bool ativo)
    {
        if (!habilitarSistemaEstadoAvatar) return;
        estadoAvatarAtivo = ativo;
        AplicarEstadoAvatar(false);
    }

    public void AlternarEstadoAvatar()
    {
        DefinirEstadoAvatar(!estadoAvatarAtivo);
    }

    private void AplicarEstadoAvatar(bool forcarEsconderUIs)
    {
        if (!habilitarSistemaEstadoAvatar) return;

        if (identidade == null) identidade = GetComponent<IdentidadePersonagem>();
        if (identidade != null)
        {
            identidade.emEstadoAvatar = estadoAvatarAtivo;
        }

        if (scriptsDobrasEstadoAvatar != null)
        {
            for (int i = 0; i < scriptsDobrasEstadoAvatar.Length; i++)
            {
                if (scriptsDobrasEstadoAvatar[i] != null)
                {
                    scriptsDobrasEstadoAvatar[i].enabled = estadoAvatarAtivo;
                }
            }
        }

        if (objetosVisuaisEstadoAvatar != null)
        {
            for (int i = 0; i < objetosVisuaisEstadoAvatar.Length; i++)
            {
                if (objetosVisuaisEstadoAvatar[i] != null)
                {
                    objetosVisuaisEstadoAvatar[i].SetActive(estadoAvatarAtivo);
                }
            }
        }

        if (!estadoAvatarAtivo && uisParaEsconderSemEstadoAvatar != null)
        {
            bool podeEsconderUI = forcarEsconderUIs || identidade == null || identidade.isPlayerControlled;
            if (podeEsconderUI)
            {
                for (int i = 0; i < uisParaEsconderSemEstadoAvatar.Length; i++)
                {
                    if (uisParaEsconderSemEstadoAvatar[i] != null)
                    {
                        uisParaEsconderSemEstadoAvatar[i].SetActive(false);
                    }
                }
            }
        }
    }

    void Update()
    {
        bool emCutscene = GameplayLockManager.Instance != null && GameplayLockManager.Instance.EmCutscene;

        if (identidade == null || identidade.isPlayerControlled)
        {
            alvoExternoIA = null;

            if (!GameplayLockManager.EstaLiberado(MecanicaJogo.Combate))
            {
                inputBuffer = false;
            }
            else if (controleAtacar != null && controleAtacar.action.WasPressedThisFrame())
            {
                if (scriptMovimento != null && scriptMovimento.isEarthSlamming) return;
                inputBuffer = true;
            }
        }
        else if (emCutscene)
        {
            inputFakeAtaque = false;
            inputBuffer = false;
        }
        else if (inputFakeAtaque)
        {
            inputFakeAtaque = false;
            if (scriptMovimento == null || !scriptMovimento.isEarthSlamming)
            {
                inputBuffer = true;
            }
        }

        if (isAttacking)
        {
            tempoDecorridoAtaque += Time.deltaTime;
            VerificarProgressoAnimacao();
        }
        else
        {
            if (comboStep > 0)
            {
                comboTimer -= Time.deltaTime;
                if (comboTimer <= 0f)
                {
                    ZerarCombo();
                }
            }

            if (inputBuffer)
            {
                inputBuffer = false;
                Atacar();
            }
        }
    }

    void FixedUpdate()
    {
        if (isAttacking && !estaEmDash && rb != null)
        {
            rb.linearVelocity = new Vector3(0f, rb.linearVelocity.y, 0f);
        }
    }

    public void DefinirAlvoExternoIA(Transform alvo)
    {
        alvoExternoIA = alvo;
    }

    public bool TentarObterPosicaoAlvoAtaque(out Vector3 posicaoAlvo)
    {
        LockOnTarget alvoLock = ObterAlvoLockOnAtivo();
        if (alvoLock != null)
        {
            posicaoAlvo = alvoLock.transform.position;
            return true;
        }

        if (EhAlvoValido(alvoAtaqueAtual))
        {
            posicaoAlvo = alvoAtaqueAtual.position;
            return true;
        }

        if (identidade != null && !identidade.isPlayerControlled && EhAlvoValido(alvoExternoIA))
        {
            posicaoAlvo = alvoExternoIA.position;
            return true;
        }

        posicaoAlvo = Vector3.zero;
        return false;
    }

    private LockOnTarget ObterAlvoLockOnAtivo()
    {
        if (LockOnSystem.Instancia != null && LockOnSystem.Instancia.EstaAtivoParaPersonagem(identidade))
        {
            return LockOnSystem.Instancia.CurrentTarget;
        }
        return null;
    }

    private bool EhAlvoValido(Transform alvo)
    {
        if (alvo == null || !alvo.gameObject.activeInHierarchy) return false;

        UniversalEnemy inimigo = alvo.GetComponentInParent<UniversalEnemy>();
        if (inimigo != null && inimigo.currentState == UniversalEnemy.EnemyState.Dead) return false;

        LockOnTarget lockTarget = alvo.GetComponentInParent<LockOnTarget>();
        if (lockTarget != null && !lockTarget.EstaValido) return false;

        return true;
    }

    private Transform ResolverMelhorAlvoParaGolpe()
    {
        LockOnTarget alvoLock = ObterAlvoLockOnAtivo();
        if (alvoLock != null)
        {
            return alvoLock.transform;
        }

        if (identidade != null && !identidade.isPlayerControlled && EhAlvoValido(alvoExternoIA))
        {
            return alvoExternoIA;
        }

        if (!buscarInimigoProximoSemLockOn) return null;

        float alcance = usarDobraAgua ? alcanceMaximoAgua : alcanceAutoMiraMeleeSemLock;
        return BuscarInimigoNoAlcance(ObterLayerInimigosValida(), alcance);
    }

    private void VirarParaPosicaoSeguro(Vector3 posAlvo)
    {
        Vector3 dirOlhar = posAlvo - transform.position;
        dirOlhar.y = 0f;

        if (dirOlhar.sqrMagnitude <= 0.04f) return;

        Quaternion rotAlvo = Quaternion.LookRotation(dirOlhar.normalized);
        transform.rotation = rotAlvo;
        if (rb != null)
        {
            rb.MoveRotation(rotAlvo);
        }
    }

    private void VerificarProgressoAnimacao()
    {
        if (scriptAnimador != null && scriptAnimador.anim != null)
        {
            Animator anim = scriptAnimador.anim;
            bool emTransicao = anim.IsInTransition(0);

            if (!entrouNoEstadoDeAtaque)
            {
                if (tempoDecorridoAtaque > 0.08f && !emTransicao)
                {
                    entrouNoEstadoDeAtaque = true;
                }
            }
            else
            {
                AnimatorStateInfo estadoAtual = anim.GetCurrentAnimatorStateInfo(0);

                if ((!emTransicao && estadoAtual.normalizedTime >= porcentagemFimAnimacao) || emTransicao)
                {
                    FinalizarAtaqueAtual();
                    return;
                }
            }
        }

        if (tempoDecorridoAtaque >= tempoSegurancaAtaque)
        {
            FinalizarAtaqueAtual();
        }
    }

    public void Atacar()
    {
        if (comboStep >= maxPassosCombo) comboStep = 0;

        comboStep++;
        isAttacking = true;
        tempoDecorridoAtaque = 0f;
        entrouNoEstadoDeAtaque = false;
        comboTimer = data != null ? data.tempoJanelaCombo : 1.0f;

        alvoAtaqueAtual = ResolverMelhorAlvoParaGolpe();
        if (alvoAtaqueAtual != null)
        {
            VirarParaPosicaoSeguro(alvoAtaqueAtual.position);
        }

        if (comboStep == 1 && bolaAguaAtiva != null)
        {
            bolaAguaAtiva.DescerBola();
            bolaAguaAtiva = null;
        }

        if (scriptMovimento != null)
        {
            scriptMovimento.isAttacking = true;
        }

        if (rotinaImpulso != null) StopCoroutine(rotinaImpulso);
        estaEmDash = false;

        if (rb != null)
        {
            rb.linearVelocity = new Vector3(0f, rb.linearVelocity.y, 0f);
            if (!rb.isKinematic) rb.angularVelocity = Vector3.zero;
        }

        if (scriptAnimador != null)
        {
            scriptAnimador.DispararAnimacaoDeAtaque(comboStep);
        }
    }

    private void ZerarCombo()
    {
        comboStep = 0;
        inputBuffer = false;
        estaEmDash = false;
        alvoAtaqueAtual = null;
        if (hitboxSoco != null) hitboxSoco.SetActive(false);

        if (bolaAguaAtiva != null)
        {
            bolaAguaAtiva.DescerBola();
            bolaAguaAtiva = null;
        }
    }

    private LayerMask ObterLayerInimigosValida()
    {
        if (layerInimigos.value != 0) return layerInimigos;
        if (data != null && data.layerInimigos.value != 0) return data.layerInimigos;
        return ~0;
    }

    public void AnimEvent_LigarAguaDireita()
    {
        if (!usarDobraAgua) return;
        DispararJabAgua(pontoAguaDireita, 0.35f);
    }

    public void AnimEvent_LigarAguaEsquerda()
    {
        if (!usarDobraAgua) return;
        DispararJabAgua(pontoAguaEsquerda, -0.35f);
    }

    public void AnimEvent_CriarBolaAgua()
    {
        if (!usarDobraAgua || prefabBolaAgua == null) return;

        if (bolaAguaAtiva != null)
        {
            bolaAguaAtiva.DescerBola();
        }

        Transform alvo = ResolverMelhorAlvoParaGolpe();
        if (alvo != null)
        {
            alvoAtaqueAtual = alvo;
            VirarParaPosicaoSeguro(alvo.position);
        }

        float dano = data != null ? data.danoAtaqueBase : 10f;
        float knockback = data != null ? data.forcaKnockback : 3f;
        LayerMask mascaraChao = scriptMovimento != null ? scriptMovimento.groundLayer : 0;

        Vector3 posChao = pontoAguaMeio != null ? pontoAguaMeio.position : (transform.position + transform.forward * 1.2f);
        bolaAguaAtiva = Instantiate(prefabBolaAgua, posChao, Quaternion.identity);
        bolaAguaAtiva.Inicializar(
            posChao,
            vfxSplashChao,
            vfxWaterExplosion,
            ObterLayerInimigosValida(),
            mascaraChao,
            dano,
            knockback,
            transform
        );
    }

    public void AnimEvent_EstourarBolaAgua()
    {
        if (!usarDobraAgua) return;

        if (bolaAguaAtiva != null)
        {
            LayerMask mascaraInimigos = ObterLayerInimigosValida();
            Transform alvo = ObterAlvoParaAgua(mascaraInimigos);

            if (alvo != null)
            {
                alvoAtaqueAtual = alvo;
                VirarParaPosicaoSeguro(alvo.position);
            }

            bolaAguaAtiva.DispararBola(transform.forward, alvo, alcanceMaximoAgua);
            bolaAguaAtiva = null;
        }
    }

    private void DispararJabAgua(Transform pontoMao, float desvioLateralNascimento)
    {
        if (prefabProjetilAgua == null) return;

        Transform refMao = pontoMao != null ? pontoMao : transform;
        LayerMask mascaraInimigos = ObterLayerInimigosValida();
        Transform alvo = ObterAlvoParaAgua(mascaraInimigos);
        if (alvo != null)
        {
            alvoAtaqueAtual = alvo;
            VirarParaPosicaoSeguro(alvo.position);
        }

        Vector3 posAtras = transform.position
            - (transform.forward * distanciaNascimentoAtras)
            + (transform.right * desvioLateralNascimento)
            + (Vector3.up * 0.9f);

        float dano = data != null ? data.danoAtaqueBase : 10f;
        float knockback = data != null ? data.forcaKnockback : 3f;
        LayerMask mascaraChao = scriptMovimento != null ? scriptMovimento.groundLayer : 0;

        ProjetilAguaKatara novoProjetil = Instantiate(prefabProjetilAgua, posAtras, Quaternion.LookRotation(transform.forward));
        novoProjetil.Inicializar(
            refMao,
            transform.forward,
            alcanceMaximoAgua,
            alvo,
            vfxWaterHit,
            mascaraInimigos,
            mascaraChao,
            transform,
            dano,
            knockback
        );
    }

    private Transform ObterAlvoParaAgua(LayerMask mascaraInimigos)
    {
        LockOnTarget alvoLock = ObterAlvoLockOnAtivo();
        if (alvoLock != null) return alvoLock.transform;

        if (identidade != null && !identidade.isPlayerControlled && EhAlvoValido(alvoExternoIA))
        {
            return alvoExternoIA;
        }

        if (EhAlvoValido(alvoAtaqueAtual))
        {
            float distAlvoAtual = DistanciaPlana(transform.position, alvoAtaqueAtual.position);
            if (distAlvoAtual <= alcanceMaximoAgua * 1.15f)
            {
                return alvoAtaqueAtual;
            }
        }

        return BuscarInimigoNoAlcance(mascaraInimigos, alcanceMaximoAgua);
    }

    private Transform BuscarInimigoNoAlcance(LayerMask mascaraInimigos, float alcanceBusca)
    {
        Collider[] hits = Physics.OverlapSphere(transform.position, alcanceBusca, mascaraInimigos);
        Transform melhorAlvo = null;
        float menorDistancia = Mathf.Infinity;

        foreach (Collider col in hits)
        {
            if (col == null || col.transform == transform || col.transform.IsChildOf(transform)) continue;

            UniversalEnemy inimigo = col.GetComponentInParent<UniversalEnemy>();
            if (inimigo == null || inimigo.currentState == UniversalEnemy.EnemyState.Dead || !inimigo.gameObject.activeInHierarchy) continue;

            Vector3 dirParaAlvo = inimigo.transform.position - transform.position;
            dirParaAlvo.y = 0f;
            float distancia = dirParaAlvo.magnitude;

            if (distancia <= 0.05f) continue;

            if (Vector3.Angle(transform.forward, dirParaAlvo / distancia) <= anguloMaximoAutoMiraSemLock && distancia < menorDistancia)
            {
                menorDistancia = distancia;
                melhorAlvo = inimigo.transform;
            }
        }

        return melhorAlvo;
    }

    public void AnimEvent_ImpulsoAtaque()
    {
        if (data == null) return;
        if (rotinaImpulso != null) StopCoroutine(rotinaImpulso);
        rotinaImpulso = StartCoroutine(RotinaDashSuave(data.avancoAtaque));
    }

    private IEnumerator RotinaDashSuave(float forcaMax)
    {
        estaEmDash = true;
        float tempoDoDash = 0.15f;
        float timer = 0f;

        bool comLockOn = ObterAlvoLockOnAtivo() != null;
        float forcaFinal = comLockOn ? (forcaMax * multiplicadorAvancoComLockOn) : forcaMax;

        Vector3 direcao = transform.forward;
        if (TentarObterPosicaoAlvoAtaque(out Vector3 posAlvoInicial))
        {
            Vector3 dirAlvo = posAlvoInicial - transform.position;
            dirAlvo.y = 0f;
            float distInicial = dirAlvo.magnitude;

            if (distInicial > margemSobreposicaoCentro)
            {
                direcao = dirAlvo / distInicial;
                VirarParaPosicaoSeguro(posAlvoInicial);
            }
            else
            {
                if (rb != null) rb.linearVelocity = new Vector3(0f, rb.linearVelocity.y, 0f);
                estaEmDash = false;
                yield break;
            }
        }

        direcao.y = 0f;
        if (direcao.sqrMagnitude > 0.001f) direcao.Normalize();

        while (timer < tempoDoDash && isAttacking)
        {
            if (TentarObterPosicaoAlvoAtaque(out Vector3 posAlvoAtual))
            {
                Vector3 paraAlvo = posAlvoAtual - transform.position;
                paraAlvo.y = 0f;
                float distAtual = paraAlvo.magnitude;

                if (distAtual <= margemSobreposicaoCentro || Vector3.Dot(paraAlvo, direcao) <= 0f)
                {
                    break;
                }

                direcao = paraAlvo / distAtual;
                if (rb != null)
                {
                    rb.MoveRotation(Quaternion.LookRotation(direcao));
                }
            }

            float velocidadeAtual = Mathf.Lerp(forcaFinal, 0f, timer / tempoDoDash);
            if (rb != null)
            {
                rb.linearVelocity = new Vector3(direcao.x * velocidadeAtual, rb.linearVelocity.y, direcao.z * velocidadeAtual);
            }

            timer += Time.fixedDeltaTime;
            yield return new WaitForFixedUpdate();
        }

        if (rb != null)
        {
            rb.linearVelocity = new Vector3(0f, rb.linearVelocity.y, 0f);
        }

        estaEmDash = false;
    }

    public void AnimEvent_LigarHitbox()
    {
        if (hitboxSoco != null) hitboxSoco.SetActive(true);
    }

    public void AnimEvent_DesligarHitbox()
    {
        if (hitboxSoco != null) hitboxSoco.SetActive(false);
    }

    public void AnimEvent_FimDoAtaque()
    {
        if (!isAttacking || !entrouNoEstadoDeAtaque || tempoDecorridoAtaque < 0.25f) return;

        if (scriptAnimador != null && scriptAnimador.anim != null)
        {
            if (scriptAnimador.anim.IsInTransition(0)) return;

            AnimatorStateInfo estadoAtual = scriptAnimador.anim.GetCurrentAnimatorStateInfo(0);
            if (estadoAtual.normalizedTime < 0.75f) return;
        }

        FinalizarAtaqueAtual();
    }

    private void FinalizarAtaqueAtual()
    {
        if (!isAttacking) return;

        isAttacking = false;
        estaEmDash = false;
        entrouNoEstadoDeAtaque = false;
        alvoAtaqueAtual = null;

        if (rotinaImpulso != null) StopCoroutine(rotinaImpulso);

        if (rb != null)
        {
            rb.linearVelocity = new Vector3(0f, rb.linearVelocity.y, 0f);
        }

        if (scriptMovimento != null)
        {
            scriptMovimento.isAttacking = false;
        }

        if (hitboxSoco != null) hitboxSoco.SetActive(false);

        if (inputBuffer)
        {
            inputBuffer = false;
            Atacar();
        }
    }

    private float DistanciaPlana(Vector3 a, Vector3 b)
    {
        float dx = a.x - b.x;
        float dz = a.z - b.z;
        return Mathf.Sqrt(dx * dx + dz * dz);
    }

    void OnDrawGizmos()
    {
        if (!mostrarGizmoAgua) return;

        Gizmos.color = new Color(0f, 0.75f, 1f, 0.85f);
        Gizmos.DrawWireSphere(transform.position, alcanceMaximoAgua);

        Gizmos.color = Color.blue;
        if (pontoAguaDireita != null) Gizmos.DrawWireSphere(pontoAguaDireita.position, 0.12f);
        if (pontoAguaEsquerda != null) Gizmos.DrawWireSphere(pontoAguaEsquerda.position, 0.12f);

        Gizmos.color = Color.cyan;
        if (pontoAguaMeio != null) Gizmos.DrawWireSphere(pontoAguaMeio.position, 0.2f);
    }

    void OnDrawGizmosSelected()
    {
        if (!mostrarGizmoCombate) return;

        float alcanceCone = usarDobraAgua ? alcanceMaximoAgua : alcanceAutoMiraMeleeSemLock;
        Gizmos.color = new Color(1f, 0.55f, 0f, 0.75f);
        Vector3 limiteEsq = Quaternion.Euler(0f, -anguloMaximoAutoMiraSemLock, 0f) * transform.forward;
        Vector3 limiteDir = Quaternion.Euler(0f, anguloMaximoAutoMiraSemLock, 0f) * transform.forward;
        Gizmos.DrawRay(transform.position + Vector3.up * 0.5f, limiteEsq * alcanceCone);
        Gizmos.DrawRay(transform.position + Vector3.up * 0.5f, limiteDir * alcanceCone);
    }
}