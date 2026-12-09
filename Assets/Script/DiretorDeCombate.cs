using UnityEngine;
using UnityEngine.AI;
using System.Collections.Generic;

public class DiretorDeCombate : MonoBehaviour
{
    public static DiretorDeCombate Instancia { get; private set; }

    [Header("Distribuição de Alvos (Aang e Katara)")]
    [SerializeField] private int inimigosNoLiderAntesDeDividir = 1;
    [SerializeField, Range(0f, 0.8f)] private float proporcaoFocoCompanheiro = 0.5f;
    [SerializeField] private float vantagemDistanciaParaTrocarAlvo = 8.0f;

    [Header("Círculo de Órbita (Cerco Contínuo)")]
    [SerializeField] private float raioCercoPadrao = 11.0f;
    [SerializeField] private float raioCercoRanged = 18.0f;
    [SerializeField] private float anguloMinimoSeparacao = 45.0f;
    [SerializeField] private float forcaSeparacaoAngular = 75.0f;
    [SerializeField] private float avancoAngularNaOrbita = 16.0f;
    [SerializeField] private float margemBuscaNavMesh = 4.0f;

    [Header("Tokens de Ataque (Por Personagem)")]
    [SerializeField] private int maxAtacantesPorAlvo = 1;
    [SerializeField] private float cooldownGlobalEntreTokens = 2.8f;

    [Header("Alerta em Grupo (Override Global)")]
    [SerializeField] private bool alertarTodosOsInimigosDaCena = false;

    [Header("Visualização (Gizmos)")]
    [SerializeField] private bool mostrarGizmos = true;
    [SerializeField] private float tamanhoMarcadorOrbita = 0.55f;

    private readonly List<Transform> alvosHerois = new List<Transform>();
    private readonly List<UniversalEnemy> inimigosEmCombate = new List<UniversalEnemy>();
    private readonly Dictionary<UniversalEnemy, Transform> alvoPorInimigo = new Dictionary<UniversalEnemy, Transform>();
    private readonly Dictionary<UniversalEnemy, float> anguloOrbitaPorInimigo = new Dictionary<UniversalEnemy, float>();
    private readonly Dictionary<UniversalEnemy, Vector3> pontoOrbitaAtualPorInimigo = new Dictionary<UniversalEnemy, Vector3>();
    private readonly Dictionary<Transform, HashSet<UniversalEnemy>> tokensPorAlvo = new Dictionary<Transform, HashSet<UniversalEnemy>>();
    private readonly Dictionary<Transform, float> cooldownPorAlvo = new Dictionary<Transform, float>();

    private Transform liderControladoCache;
    private float timerAtualizarHerois = 0f;

    void Awake()
    {
        if (Instancia != null && Instancia != this)
        {
            Destroy(gameObject);
            return;
        }
        Instancia = this;
    }

    void OnDestroy()
    {
        if (Instancia == this)
        {
            Instancia = null;
        }
    }

    void Update()
    {
        timerAtualizarHerois -= Time.deltaTime;
        if (timerAtualizarHerois <= 0f)
        {
            timerAtualizarHerois = 0.25f;
            AtualizarListaDeHerois();
        }

        AtualizarCooldownsDeTokens();
        LimparInimigosInvalidos();
    }

    public float ObterRaioCerco(bool usarRaioRanged)
    {
        return usarRaioRanged ? raioCercoRanged : raioCercoPadrao;
    }

    public Transform ObterLiderControlado()
    {
        if (liderControladoCache == null || !liderControladoCache.gameObject.activeInHierarchy)
        {
            AtualizarListaDeHerois();
        }
        return liderControladoCache;
    }

    public Transform ResolverAlvoPersonagem(Transform candidato)
    {
        if (candidato == null) return ObterLiderControlado();

        IdentidadePersonagem id = candidato.GetComponentInParent<IdentidadePersonagem>();
        if (id != null && id.gameObject.activeInHierarchy)
        {
            return id.transform;
        }

        AtualizarListaDeHerois();
        Transform maisProximo = null;
        float menorDist = Mathf.Infinity;

        for (int i = 0; i < alvosHerois.Count; i++)
        {
            Transform heroi = alvosHerois[i];
            if (heroi == null || !heroi.gameObject.activeInHierarchy) continue;

            float dist = Vector3.SqrMagnitude(heroi.position - candidato.position);
            if (dist < menorDist)
            {
                menorDist = dist;
                maisProximo = heroi;
            }
        }

        return maisProximo != null ? maisProximo : candidato;
    }

    public Transform RegistrarEmCombate(UniversalEnemy inimigo, Transform alvoSugerido, bool forcarAlvo)
    {
        if (inimigo == null) return null;

        AtualizarListaDeHerois();

        if (!inimigosEmCombate.Contains(inimigo))
        {
            inimigosEmCombate.Add(inimigo);
        }

        Transform alvoResolvido = ResolverAlvoPersonagem(alvoSugerido);
        Transform alvoEscolhido = forcarAlvo && alvoResolvido != null
            ? alvoResolvido
            : EscolherAlvoBalanceado(inimigo, alvoResolvido);

        if (alvoEscolhido == null)
        {
            alvoEscolhido = ObterLiderControlado();
        }

        if (alvoPorInimigo.TryGetValue(inimigo, out Transform alvoAnterior) && alvoAnterior != alvoEscolhido)
        {
            RemoverTokenDoInimigo(inimigo, false);
        }

        alvoPorInimigo[inimigo] = alvoEscolhido;

        if (alvoEscolhido != null)
        {
            float anguloInicial = CalcularAnguloAtual(alvoEscolhido.position, inimigo.transform.position);
            anguloOrbitaPorInimigo[inimigo] = anguloInicial;
        }

        return alvoEscolhido;
    }

    public void RemoverDeCombate(UniversalEnemy inimigo)
    {
        if (inimigo == null) return;

        inimigosEmCombate.Remove(inimigo);
        alvoPorInimigo.Remove(inimigo);
        anguloOrbitaPorInimigo.Remove(inimigo);
        pontoOrbitaAtualPorInimigo.Remove(inimigo);
        RemoverTokenDoInimigo(inimigo, false);
    }

    public Transform ObterAlvoDoInimigo(UniversalEnemy inimigo)
    {
        if (inimigo == null) return ObterLiderControlado();

        if (alvoPorInimigo.TryGetValue(inimigo, out Transform alvo) && alvo != null && alvo.gameObject.activeInHierarchy)
        {
            return alvo;
        }

        return RegistrarEmCombate(inimigo, null, false);
    }

    public bool SolicitarTokenDeAtaque(UniversalEnemy inimigo)
    {
        if (inimigo == null || inimigo.currentState == UniversalEnemy.EnemyState.Dead) return false;

        LimparInimigosInvalidos();

        Transform alvo = ObterAlvoDoInimigo(inimigo);
        if (alvo == null) return false;

        HashSet<UniversalEnemy> grupoTokens = ObterConjuntoDeTokens(alvo);
        if (grupoTokens.Contains(inimigo)) return true;

        if (cooldownPorAlvo.TryGetValue(alvo, out float cd) && cd > 0f) return false;
        if (grupoTokens.Count >= Mathf.Max(1, maxAtacantesPorAlvo)) return false;

        grupoTokens.Add(inimigo);
        return true;
    }

    public void DevolverTokenDeAtaque(UniversalEnemy inimigo)
    {
        if (inimigo == null) return;
        RemoverTokenDoInimigo(inimigo, true);
    }

    public bool PossuiToken(UniversalEnemy inimigo)
    {
        if (inimigo == null) return false;

        foreach (KeyValuePair<Transform, HashSet<UniversalEnemy>> par in tokensPorAlvo)
        {
            if (par.Value.Contains(inimigo)) return true;
        }
        return false;
    }

    public Vector3 AtualizarEObterPontoOrbita(
        UniversalEnemy inimigo,
        float direcaoOrbita,
        float velocidadeAngularGraus,
        float deslocamentoRadial,
        bool usarRaioRanged,
        float deltaTime,
        out bool pontoBloqueado)
    {
        pontoBloqueado = false;
        Transform alvo = ObterAlvoDoInimigo(inimigo);
        if (alvo == null) return inimigo.transform.position;

        if (!anguloOrbitaPorInimigo.TryGetValue(inimigo, out float anguloAtual))
        {
            anguloAtual = CalcularAnguloAtual(alvo.position, inimigo.transform.position);
        }

        float anguloRealAtual = CalcularAnguloAtual(alvo.position, inimigo.transform.position);
        float diferencaParaReal = Mathf.DeltaAngle(anguloAtual, anguloRealAtual);
        if (Mathf.Abs(diferencaParaReal) > 55f)
        {
            anguloAtual = anguloRealAtual;
        }

        anguloAtual += direcaoOrbita * velocidadeAngularGraus * deltaTime;

        float empurraoSeparacao = CalcularEmpurraoAngular(inimigo, alvo, anguloAtual);
        anguloAtual += empurraoSeparacao * deltaTime;
        anguloAtual = Mathf.Repeat(anguloAtual, 360f);

        anguloOrbitaPorInimigo[inimigo] = anguloAtual;

        float avanco = Mathf.Abs(velocidadeAngularGraus) > 0.1f ? (direcaoOrbita * avancoAngularNaOrbita) : 0f;
        float anguloDestino = anguloAtual + avanco;
        float raioBase = usarRaioRanged ? raioCercoRanged : raioCercoPadrao;
        float raioFinal = Mathf.Max(2.5f, raioBase + deslocamentoRadial);

        Vector3 dir = Quaternion.Euler(0f, anguloDestino, 0f) * Vector3.forward;
        Vector3 pontoDesejado = alvo.position + (dir * raioFinal);

        if (NavMesh.SamplePosition(pontoDesejado, out NavMeshHit hitNav, margemBuscaNavMesh, NavMesh.AllAreas))
        {
            float distDesvio = Vector3.Distance(
                new Vector3(pontoDesejado.x, 0f, pontoDesejado.z),
                new Vector3(hitNav.position.x, 0f, hitNav.position.z)
            );

            if (distDesvio > margemBuscaNavMesh * 0.75f)
            {
                pontoBloqueado = true;
            }

            pontoOrbitaAtualPorInimigo[inimigo] = hitNav.position;
            return hitNav.position;
        }

        pontoBloqueado = true;
        pontoOrbitaAtualPorInimigo[inimigo] = alvo.position;
        return alvo.position;
    }

    public void AlertarAliadosProximos(UniversalEnemy origem, Transform alvo, float raioAlerta)
    {
        if (origem == null) return;

        Transform alvoResolvido = ResolverAlvoPersonagem(alvo);
        if (alvoResolvido == null) return;

        UniversalEnemy[] todosInimigos = FindObjectsByType<UniversalEnemy>(FindObjectsSortMode.None);
        float raioQuadrado = raioAlerta * raioAlerta;

        for (int i = 0; i < todosInimigos.Length; i++)
        {
            UniversalEnemy aliado = todosInimigos[i];
            if (aliado == null || aliado == origem || !aliado.gameObject.activeInHierarchy) continue;

            if (alertarTodosOsInimigosDaCena)
            {
                aliado.ReceberAlertaDeGrupo(alvoResolvido);
                continue;
            }

            float distOrigemSq = Vector3.SqrMagnitude(aliado.transform.position - origem.transform.position);
            if (distOrigemSq <= raioQuadrado)
            {
                aliado.ReceberAlertaDeGrupo(alvoResolvido);
            }
        }
    }

    private Transform EscolherAlvoBalanceado(UniversalEnemy inimigo, Transform alvoSugerido)
    {
        if (alvosHerois.Count == 0) return alvoSugerido;
        if (alvosHerois.Count == 1) return alvosHerois[0];

        Transform lider = ObterLiderControlado();
        Transform companheiro = null;

        for (int i = 0; i < alvosHerois.Count; i++)
        {
            if (alvosHerois[i] != null && alvosHerois[i] != lider && alvosHerois[i].gameObject.activeInHierarchy)
            {
                companheiro = alvosHerois[i];
                break;
            }
        }

        if (lider == null) return companheiro != null ? companheiro : alvoSugerido;
        if (companheiro == null) return lider;

        int contagemLider = ContarInimigosNoAlvo(lider, inimigo);
        int contagemCompanheiro = ContarInimigosNoAlvo(companheiro, inimigo);

        float distLider = Vector3.Distance(inimigo.transform.position, lider.position);
        float distCompanheiro = Vector3.Distance(inimigo.transform.position, companheiro.position);

        if (distCompanheiro + vantagemDistanciaParaTrocarAlvo < distLider)
        {
            return companheiro;
        }

        if (contagemLider < inimigosNoLiderAntesDeDividir)
        {
            return lider;
        }

        int totalOutros = contagemLider + contagemCompanheiro;
        float razaoAtualCompanheiro = totalOutros > 0 ? (float)contagemCompanheiro / totalOutros : 0f;

        if (razaoAtualCompanheiro < proporcaoFocoCompanheiro)
        {
            return companheiro;
        }

        return contagemCompanheiro < contagemLider && Random.value < proporcaoFocoCompanheiro ? companheiro : lider;
    }

    private int ContarInimigosNoAlvo(Transform alvo, UniversalEnemy ignorar)
    {
        int total = 0;
        foreach (KeyValuePair<UniversalEnemy, Transform> par in alvoPorInimigo)
        {
            if (par.Key != null && par.Key != ignorar && par.Value == alvo && par.Key.currentState != UniversalEnemy.EnemyState.Dead)
            {
                total++;
            }
        }
        return total;
    }

    private float CalcularEmpurraoAngular(UniversalEnemy inimigo, Transform alvo, float anguloInimigo)
    {
        float empurraoTotal = 0f;

        for (int i = 0; i < inimigosEmCombate.Count; i++)
        {
            UniversalEnemy outro = inimigosEmCombate[i];
            if (outro == null || outro == inimigo) continue;
            if (!alvoPorInimigo.TryGetValue(outro, out Transform alvoOutro) || alvoOutro != alvo) continue;

            float anguloOutro = anguloOrbitaPorInimigo.TryGetValue(outro, out float angSalvo)
                ? angSalvo
                : CalcularAnguloAtual(alvo.position, outro.transform.position);

            float delta = Mathf.DeltaAngle(anguloOutro, anguloInimigo);
            float absDelta = Mathf.Abs(delta);

            if (absDelta < anguloMinimoSeparacao)
            {
                float sinal = delta >= 0f ? 1f : -1f;
                if (absDelta < 0.5f)
                {
                    sinal = inimigo.GetInstanceID() > outro.GetInstanceID() ? 1f : -1f;
                }

                float intensidade = 1f - (absDelta / Mathf.Max(1f, anguloMinimoSeparacao));
                empurraoTotal += sinal * forcaSeparacaoAngular * intensidade;
            }
        }

        return empurraoTotal;
    }

    private float CalcularAnguloAtual(Vector3 centro, Vector3 posicao)
    {
        Vector3 offset = posicao - centro;
        offset.y = 0f;
        if (offset.sqrMagnitude < 0.001f) return 0f;
        return Mathf.Atan2(offset.x, offset.z) * Mathf.Rad2Deg;
    }

    private HashSet<UniversalEnemy> ObterConjuntoDeTokens(Transform alvo)
    {
        if (!tokensPorAlvo.TryGetValue(alvo, out HashSet<UniversalEnemy> conjunto))
        {
            conjunto = new HashSet<UniversalEnemy>();
            tokensPorAlvo[alvo] = conjunto;
        }
        return conjunto;
    }

    private void RemoverTokenDoInimigo(UniversalEnemy inimigo, bool aplicarCooldownCompleto)
    {
        foreach (KeyValuePair<Transform, HashSet<UniversalEnemy>> par in tokensPorAlvo)
        {
            if (par.Value.Remove(inimigo))
            {
                float novoCd = aplicarCooldownCompleto ? cooldownGlobalEntreTokens : cooldownGlobalEntreTokens * 0.5f;
                if (!cooldownPorAlvo.ContainsKey(par.Key) || cooldownPorAlvo[par.Key] < novoCd)
                {
                    cooldownPorAlvo[par.Key] = novoCd;
                }
            }
        }
    }

    private void AtualizarCooldownsDeTokens()
    {
        if (cooldownPorAlvo.Count == 0) return;

        List<Transform> chaves = new List<Transform>(cooldownPorAlvo.Keys);
        for (int i = 0; i < chaves.Count; i++)
        {
            Transform chave = chaves[i];
            if (chave == null)
            {
                cooldownPorAlvo.Remove(chave);
                continue;
            }

            if (cooldownPorAlvo[chave] > 0f)
            {
                cooldownPorAlvo[chave] -= Time.deltaTime;
            }
        }
    }

    private void AtualizarListaDeHerois()
    {
        alvosHerois.Clear();
        liderControladoCache = null;

        IdentidadePersonagem[] personagens = FindObjectsByType<IdentidadePersonagem>(FindObjectsSortMode.None);
        for (int i = 0; i < personagens.Length; i++)
        {
            if (personagens[i] == null || !personagens[i].gameObject.activeInHierarchy) continue;
            alvosHerois.Add(personagens[i].transform);
            if (personagens[i].isPlayerControlled)
            {
                liderControladoCache = personagens[i].transform;
            }
        }

        if (alvosHerois.Count == 0)
        {
            GameObject[] players = GameObject.FindGameObjectsWithTag("Player");
            for (int i = 0; i < players.Length; i++)
            {
                if (players[i] != null && players[i].activeInHierarchy)
                {
                    alvosHerois.Add(players[i].transform);
                }
            }
        }

        if (liderControladoCache == null && alvosHerois.Count > 0)
        {
            liderControladoCache = alvosHerois[0];
        }
    }

    private void LimparInimigosInvalidos()
    {
        for (int i = inimigosEmCombate.Count - 1; i >= 0; i--)
        {
            UniversalEnemy inimigo = inimigosEmCombate[i];
            if (inimigo == null || !inimigo.gameObject.activeInHierarchy || inimigo.currentState == UniversalEnemy.EnemyState.Dead)
            {
                if (inimigo != null)
                {
                    alvoPorInimigo.Remove(inimigo);
                    anguloOrbitaPorInimigo.Remove(inimigo);
                    pontoOrbitaAtualPorInimigo.Remove(inimigo);
                    RemoverTokenDoInimigo(inimigo, false);
                }
                inimigosEmCombate.RemoveAt(i);
            }
        }

        foreach (KeyValuePair<Transform, HashSet<UniversalEnemy>> par in tokensPorAlvo)
        {
            List<UniversalEnemy> invalidos = null;
            foreach (UniversalEnemy atacante in par.Value)
            {
                if (atacante == null || !atacante.gameObject.activeInHierarchy || atacante.currentState == UniversalEnemy.EnemyState.Dead)
                {
                    if (invalidos == null) invalidos = new List<UniversalEnemy>();
                    invalidos.Add(atacante);
                }
            }

            if (invalidos != null)
            {
                for (int i = 0; i < invalidos.Count; i++)
                {
                    par.Value.Remove(invalidos[i]);
                }
            }
        }
    }

    void OnDrawGizmos()
    {
        if (!mostrarGizmos) return;

        List<Transform> centros = new List<Transform>();
        if (Application.isPlaying && alvosHerois.Count > 0)
        {
            centros.AddRange(alvosHerois);
        }
        else
        {
            IdentidadePersonagem[] personagens = FindObjectsByType<IdentidadePersonagem>(FindObjectsSortMode.None);
            for (int i = 0; i < personagens.Length; i++)
            {
                if (personagens[i] != null && personagens[i].gameObject.activeInHierarchy)
                {
                    centros.Add(personagens[i].transform);
                }
            }

            if (centros.Count == 0)
            {
                GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
                if (playerObj != null) centros.Add(playerObj.transform);
            }
        }

        for (int i = 0; i < centros.Count; i++)
        {
            Transform centro = centros[i];
            if (centro == null) continue;

            IdentidadePersonagem id = centro.GetComponent<IdentidadePersonagem>();
            bool ehLider = id == null || id.isPlayerControlled;

            Gizmos.color = ehLider ? new Color(0.2f, 0.85f, 1f, 0.55f) : new Color(0.85f, 0.35f, 1f, 0.55f);
            DesenharCirculoNoChao(centro.position, raioCercoPadrao, 32);

            Gizmos.color = new Color(1f, 0.5f, 0.1f, 0.35f);
            DesenharCirculoNoChao(centro.position, raioCercoRanged, 32);
        }

        if (!Application.isPlaying) return;

        foreach (KeyValuePair<UniversalEnemy, Vector3> par in pontoOrbitaAtualPorInimigo)
        {
            UniversalEnemy inimigo = par.Key;
            if (inimigo == null) continue;

            bool comToken = PossuiToken(inimigo);
            Transform alvo = alvoPorInimigo.TryGetValue(inimigo, out Transform t) ? t : null;
            bool focandoLider = alvo == null || alvo == liderControladoCache;

            if (comToken) Gizmos.color = Color.yellow;
            else if (focandoLider) Gizmos.color = Color.red;
            else Gizmos.color = Color.magenta;

            Gizmos.DrawSphere(par.Value, tamanhoMarcadorOrbita);
            Gizmos.DrawLine(inimigo.transform.position + Vector3.up * 0.6f, par.Value);
        }
    }

    private void DesenharCirculoNoChao(Vector3 centro, float raio, int segmentos)
    {
        Vector3 anterior = centro + Vector3.forward * raio;
        for (int i = 1; i <= segmentos; i++)
        {
            float ang = (i / (float)segmentos) * Mathf.PI * 2f;
            Vector3 atual = centro + new Vector3(Mathf.Sin(ang) * raio, 0f, Mathf.Cos(ang) * raio);
            Gizmos.DrawLine(anterior, atual);
            anterior = atual;
        }
    }
}