using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Events;
using UnityEngine.SceneManagement;
using TMPro;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;

[System.Serializable]
public class RotaDePatrulha
{
    public string nomeDoPath = "Path 1";
    public Color corGizmo = Color.green;
    public bool fecharLoopNoGizmo = true;
    public Transform[] pontos;
}

public class EnemyWaveSpawner : MonoBehaviour
{
    [Header("Prefabs e Pontos de Spawn")]
    public GameObject[] prefabsInimigos;
    public Transform[] pontosDeSpawn;

    [Header("Paths de Patrulha")]
    public RotaDePatrulha[] rotasDePatrulha;

    [Header("Configuração das Waves")]
    public bool aguardarEventoParaIniciar = true;
    public int totalDeWaves = 3;
    public int inimigosPorSpawnerPorWave = 2;
    public float atrasoInicial = 1.0f;
    public float intervaloEntreSpawns = 0.4f;
    public float tempoEntreWaves = 2.0f;
    public float raioEspalhamentoSpawn = 2.5f;

    [Header("HUD de Inimigos")]
    public GameObject painelHudInimigos;
    public TMP_Text textoInimigosRestantes;
    public string prefixoTextoHud = "Inimigos restantes: ";

    [Header("Reset da Cena ao Vencer")]
    public bool resetarCenaAoFinalizar = true;
    public float tempoAntesDeResetarCena = 2.0f;

    [Header("Visualização (Gizmos)")]
    public bool mostrarGizmos = true;
    public float tamanhoBolinhaGizmo = 0.6f;

    [Header("Eventos")]
    public UnityEvent aoIniciarWave;
    public UnityEvent aoConcluirWave;
    public UnityEvent aoConcluirTodasWaves;

    [Header("Status (Somente Leitura)")]
    public int waveAtual = 0;
    public int inimigosVivosAgora = 0;
    public int inimigosRestantesNoTotal = 0;
    public int totalSpawnados = 0;
    public bool wavesConcluidas = false;

    private List<GameObject> inimigosDaWaveAtual = new List<GameObject>();
    private bool executando = false;

    void Awake()
    {
        if (painelHudInimigos != null)
        {
            painelHudInimigos.SetActive(false);
        }
    }

    void Start()
    {
        if (!aguardarEventoParaIniciar)
        {
            IniciarSistemaDeWaves();
        }
    }

    public void IniciarSistemaDeWaves()
    {
        if (executando || wavesConcluidas) return;
        if (prefabsInimigos == null || prefabsInimigos.Length == 0) return;
        if (pontosDeSpawn == null || pontosDeSpawn.Length == 0) return;

        int spawnersValidos = 0;
        for (int i = 0; i < pontosDeSpawn.Length; i++)
        {
            if (pontosDeSpawn[i] != null) spawnersValidos++;
        }

        inimigosRestantesNoTotal = totalDeWaves * inimigosPorSpawnerPorWave * spawnersValidos;

        if (painelHudInimigos != null)
        {
            painelHudInimigos.SetActive(true);
        }
        AtualizarTextoHud();

        StartCoroutine(RotinaDasWaves());
    }

    private IEnumerator RotinaDasWaves()
    {
        executando = true;
        yield return new WaitForSeconds(atrasoInicial);

        for (int w = 1; w <= totalDeWaves; w++)
        {
            waveAtual = w;
            inimigosDaWaveAtual.Clear();
            aoIniciarWave?.Invoke();

            int indiceInimigoNaWave = 0;

            for (int n = 0; n < inimigosPorSpawnerPorWave; n++)
            {
                for (int s = 0; s < pontosDeSpawn.Length; s++)
                {
                    if (pontosDeSpawn[s] == null) continue;
                    SpawnarInimigoNoPonto(pontosDeSpawn[s], indiceInimigoNaWave);
                    indiceInimigoNaWave++;
                }

                if (n < inimigosPorSpawnerPorWave - 1 && intervaloEntreSpawns > 0f)
                {
                    yield return new WaitForSeconds(intervaloEntreSpawns);
                }
            }

            while (ContarInimigosVivosNaWave() > 0)
            {
                yield return new WaitForSeconds(0.25f);
            }

            aoConcluirWave?.Invoke();

            if (w < totalDeWaves)
            {
                yield return new WaitForSeconds(tempoEntreWaves);
            }
        }

        inimigosVivosAgora = 0;
        inimigosRestantesNoTotal = 0;
        AtualizarTextoHud();

        wavesConcluidas = true;
        executando = false;
        aoConcluirTodasWaves?.Invoke();

        if (resetarCenaAoFinalizar)
        {
            yield return new WaitForSeconds(tempoAntesDeResetarCena);
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }
    }

    private void SpawnarInimigoNoPonto(Transform ponto, int indiceNaWave)
    {
        GameObject prefabEscolhido = prefabsInimigos[Random.Range(0, prefabsInimigos.Length)];
        if (prefabEscolhido == null) return;

        Vector2 desvio2D = Random.insideUnitCircle * raioEspalhamentoSpawn;
        Vector3 posDesejada = ponto.position + new Vector3(desvio2D.x, 0f, desvio2D.y);

        if (NavMesh.SamplePosition(posDesejada, out NavMeshHit hitNav, 6.0f, NavMesh.AllAreas))
        {
            posDesejada = hitNav.position;
        }

        GameObject novoInimigo = Instantiate(prefabEscolhido, posDesejada, ponto.rotation);
        inimigosDaWaveAtual.Add(novoInimigo);
        totalSpawnados++;
        inimigosVivosAgora = inimigosDaWaveAtual.Count;

        ConfigurarPathDoInimigo(novoInimigo, indiceNaWave);
    }

    private void ConfigurarPathDoInimigo(GameObject inimigoObj, int indiceNaWave)
    {
        if (rotasDePatrulha == null || rotasDePatrulha.Length == 0) return;

        RotaDePatrulha rotaEscolhida = rotasDePatrulha[indiceNaWave % rotasDePatrulha.Length];
        if (rotaEscolhida == null || rotaEscolhida.pontos == null || rotaEscolhida.pontos.Length == 0) return;

        List<Transform> pontosValidos = new List<Transform>();
        for (int i = 0; i < rotaEscolhida.pontos.Length; i++)
        {
            if (rotaEscolhida.pontos[i] != null) pontosValidos.Add(rotaEscolhida.pontos[i]);
        }

        if (pontosValidos.Count == 0) return;

        Transform[] arrayPontos = pontosValidos.ToArray();

        UniversalEnemy scriptInimigo = inimigoObj.GetComponent<UniversalEnemy>();
        if (scriptInimigo != null)
        {
            AplicarPathPorReflexao(scriptInimigo, arrayPontos);
        }

        NavMeshAgent agent = inimigoObj.GetComponent<NavMeshAgent>();
        if (agent != null && agent.enabled && agent.isOnNavMesh)
        {
            agent.SetDestination(arrayPontos[0].position);
        }
    }

    private void AplicarPathPorReflexao(Component alvo, Transform[] rota)
    {
        string[] nomesPossiveis = new string[]
        {
            "patrolPoints",
            "pontosDePatrulha",
            "pontosPatrulha",
            "waypoints",
            "patrolWaypoints",
            "pathPoints",
            "patrolTarget",
            "pontoPatrulha"
        };

        BindingFlags flags = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance;
        System.Type tipo = alvo.GetType();

        foreach (string nome in nomesPossiveis)
        {
            FieldInfo campo = tipo.GetField(nome, flags);
            if (campo == null) continue;

            if (campo.FieldType == typeof(Transform[]))
            {
                campo.SetValue(alvo, rota);
                return;
            }
            if (campo.FieldType == typeof(List<Transform>))
            {
                campo.SetValue(alvo, new List<Transform>(rota));
                return;
            }
            if (campo.FieldType == typeof(Transform) && rota.Length > 0)
            {
                campo.SetValue(alvo, rota[0]);
                return;
            }
        }
    }

    private int ContarInimigosVivosNaWave()
    {
        int vivos = 0;
        int mortosNesteCiclo = 0;

        for (int i = inimigosDaWaveAtual.Count - 1; i >= 0; i--)
        {
            GameObject obj = inimigosDaWaveAtual[i];
            if (obj == null || !obj.activeInHierarchy)
            {
                inimigosDaWaveAtual.RemoveAt(i);
                mortosNesteCiclo++;
                continue;
            }

            UniversalEnemy scriptInimigo = obj.GetComponent<UniversalEnemy>();
            if (scriptInimigo != null && scriptInimigo.currentState == UniversalEnemy.EnemyState.Dead)
            {
                inimigosDaWaveAtual.RemoveAt(i);
                mortosNesteCiclo++;
                continue;
            }

            vivos++;
        }

        if (mortosNesteCiclo > 0)
        {
            inimigosRestantesNoTotal = Mathf.Max(0, inimigosRestantesNoTotal - mortosNesteCiclo);
            AtualizarTextoHud();
        }

        inimigosVivosAgora = vivos;
        return vivos;
    }

    private void AtualizarTextoHud()
    {
        if (textoInimigosRestantes != null)
        {
            textoInimigosRestantes.text = prefixoTextoHud + inimigosRestantesNoTotal;
        }
    }

    void OnDrawGizmos()
    {
        if (!mostrarGizmos) return;

        if (pontosDeSpawn != null)
        {
            for (int i = 0; i < pontosDeSpawn.Length; i++)
            {
                if (pontosDeSpawn[i] == null) continue;

                Gizmos.color = new Color(1f, 0.3f, 0.1f, 0.95f);
                Gizmos.DrawSphere(pontosDeSpawn[i].position, tamanhoBolinhaGizmo);

                Gizmos.color = new Color(1f, 0.5f, 0.1f, 0.5f);
                Gizmos.DrawWireSphere(pontosDeSpawn[i].position, raioEspalhamentoSpawn);
            }
        }

        if (rotasDePatrulha == null) return;

        for (int r = 0; r < rotasDePatrulha.Length; r++)
        {
            RotaDePatrulha rota = rotasDePatrulha[r];
            if (rota == null || rota.pontos == null || rota.pontos.Length == 0) continue;

            Gizmos.color = rota.corGizmo;

            Transform primeiroValido = null;
            Transform anteriorValido = null;

            for (int p = 0; p < rota.pontos.Length; p++)
            {
                Transform pt = rota.pontos[p];
                if (pt == null) continue;

                Gizmos.DrawSphere(pt.position, tamanhoBolinhaGizmo * 0.75f);
                Gizmos.DrawWireSphere(pt.position, tamanhoBolinhaGizmo * 1.25f);

                if (primeiroValido == null) primeiroValido = pt;

                if (anteriorValido != null)
                {
                    Gizmos.DrawLine(anteriorValido.position, pt.position);
                }

                anteriorValido = pt;
            }

            if (rota.fecharLoopNoGizmo && primeiroValido != null && anteriorValido != null && primeiroValido != anteriorValido)
            {
                Gizmos.DrawLine(anteriorValido.position, primeiroValido.position);
            }

            if (primeiroValido != null && pontosDeSpawn != null && pontosDeSpawn.Length > 0)
            {
                Transform spawnerCorrespondente = pontosDeSpawn[r % pontosDeSpawn.Length];
                if (spawnerCorrespondente != null)
                {
                    Color corConexao = rota.corGizmo;
                    corConexao.a = 0.35f;
                    Gizmos.color = corConexao;
                    Gizmos.DrawLine(spawnerCorrespondente.position, primeiroValido.position);
                }
            }
        }
    }
}