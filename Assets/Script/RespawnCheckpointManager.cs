using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Events;
using UnityEngine.SceneManagement;

[DefaultExecutionOrder(-500)]
public class RespawnCheckpointManager : MonoBehaviour
{
    public static RespawnCheckpointManager Instance { get; private set; }

    [Header("Spawns da Fase (Ordem dos Cilindros)")]
    [SerializeField] private List<Transform> spawnsDaFase = new List<Transform>();
    [SerializeField, Min(1f)] private float raioDeteccaoCilindro = 7f;
    [SerializeField, Min(1f)] private float toleranciaAltura = 5f;
    [SerializeField] private bool apenasAvancarOrdem = true;

    [Header("Personagens")]
    [SerializeField] private IdentidadePersonagem identidadeAang;
    [SerializeField] private IdentidadePersonagem identidadeKatara;
    [SerializeField] private Vector3 offsetParceiroNoRespawn = new Vector3(-1.6f, 0f, -1.2f);

    [Header("Explosao LEGO na Morte")]
    [SerializeField] private bool explodirLegoNoVazio = true;
    [SerializeField] private bool explodirLegoNoCombate = true;
    [SerializeField, Min(0f)] private float esperaAposExplosaoVazio = 0.55f;
    [SerializeField, Min(0f)] private float esperaAposExplosaoCombate = 0.85f;

    [Header("Fade Preto de Morte e Troca de Cena")]
    [SerializeField] private CanvasGroup telaFadePreto;
    [SerializeField, Min(0.05f)] private float duracaoFadeSaidaMorte = 0.35f;
    [SerializeField, Min(0f)] private float pausaPretoRespawn = 0.2f;
    [SerializeField, Min(0.05f)] private float duracaoFadeEntradaRespawn = 0.45f;
    [SerializeField, Min(0.1f)] private float duracaoFadeTrocaCena = 0.9f;

    [Header("Save da Fase (Desmarcar Para Testes Limpos)")]
    [SerializeField] private bool habilitarSaveELoad = false;
    [SerializeField] private string nomeFaseNoSave = "Estrada do Avatar";
    [SerializeField, Min(1)] private int totalEtapasPara100PorCento = 4;
    [SerializeField, Min(1)] private int totalCoracoesDaFase = 4;
    [SerializeField] private MonoBehaviour scriptCutsceneInicialParaDesativar;
    [SerializeField] private bool desativarObjetoDaCutsceneInicial = false;
    [SerializeField] private List<MonoBehaviour> scriptsExtrasParaDesativarNoLoad = new List<MonoBehaviour>();
    [SerializeField] private List<CilindroTutorialController> cilindrosNaOrdemDaFase = new List<CilindroTutorialController>();
    [SerializeField] private List<MecanicaJogo> mecanicasBasicasLiberadasNoLoad = new List<MecanicaJogo>
    {
        MecanicaJogo.Movimento,
        MecanicaJogo.Pulo,
        MecanicaJogo.Camera
    };

    [Header("Liberacao Total e HUD no Load")]
    [SerializeField] private bool liberarTudoAoAtingirSpawn = true;
    [SerializeField, Min(0)] private int indiceSpawnParaLiberarTudo = 3;
    [SerializeField] private bool liberarTudoSeFaseConcluida = true;
    [SerializeField] private bool esconderBarraTutorialHUDNoLoad = true;
    [SerializeField] private List<GameObject> objetosHUDTutorialParaEsconderNoLoad = new List<GameObject>();
    [SerializeField] private List<GameObject> objetosHUDGameplayParaAtivarNoLoad = new List<GameObject>();

    [Header("Restauracao do Portao, Caixa e Manivela no Load")]
    [SerializeField] private bool restaurarPortaoECaixaAoAtingirSpawn = true;
    [SerializeField, Min(0)] private int indiceSpawnAposPortao = 3;
    [SerializeField] private PortaoManivela portaoManivelaDaFase;
    [SerializeField] private UnityEvent aoRestaurarEstadoPosPortaoNoLoad;

    [Header("Cenario da Cutscene Inicial Para Manter Erguido no Load (Opcional)")]
    [SerializeField] private List<ReveladorFadeEstrada> reveladoresExtrasNoLoad = new List<ReveladorFadeEstrada>();
    [SerializeField] private List<ElevadorObstaculosCutscene> elevadoresExtrasNoLoad = new List<ElevadorObstaculosCutscene>();
    [SerializeField] private List<MontadorPecasCeuCutscene> montadoresExtrasNoLoad = new List<MontadorPecasCeuCutscene>();

    [Header("Debug e Gizmos")]
    [SerializeField] private int indiceSpawnAtual = 0;
    [SerializeField] private bool mostrarGizmos = true;

    private readonly List<CilindroTutorialController> cilindrosRestauradosNoLoad = new List<CilindroTutorialController>();
    private Transform pontoRespawnOverride;
    private bool estaRespawnando;
    private bool estaTrocandoCena;
    private bool deveCarregarSaveNestaCena;
    private bool aplicandoSaveNoMomento;

    public bool EstaRespawnando => estaRespawnando;
    public int IndiceSpawnAtual => indiceSpawnAtual;
    public bool SaveHabilitado => habilitarSaveELoad;
    public bool EstaAplicandoSave => aplicandoSaveNoMomento;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        ResolverPersonagensSeVazio();

        if (habilitarSaveELoad && ExisteSaveParaCenaAtual())
        {
            deveCarregarSaveNestaCena = true;
            DesativarCutsceneInicial();
        }
    }

    private void Start()
    {
        if (deveCarregarSaveNestaCena)
        {
            AplicarSaveDaCena();
            StartCoroutine(AplicarVisuaisEReforcarSaveAposPrimeiroFrame());
        }
    }

    private void Update()
    {
        if (estaRespawnando || estaTrocandoCena) return;
        if (spawnsDaFase == null || spawnsDaFase.Count == 0) return;

        VerificarEntradaNosSpawns();
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
        }
    }

    public void DefinirSpawnAtual(int novoIndice, bool salvarEmDisco = true)
    {
        if (spawnsDaFase == null || spawnsDaFase.Count == 0) return;

        int clamped = Mathf.Clamp(novoIndice, 0, spawnsDaFase.Count - 1);
        if (apenasAvancarOrdem && clamped <= indiceSpawnAtual) return;

        indiceSpawnAtual = clamped;
        pontoRespawnOverride = null;

        if (salvarEmDisco && habilitarSaveELoad)
        {
            SaveSystemLEGO.SalvarCheckpoint(
                SceneManager.GetActiveScene().name,
                nomeFaseNoSave,
                indiceSpawnAtual.ToString(),
                totalCoracoesDaFase
            );
        }
    }

    public void AtivarCheckpoint(CilindroTutorialController cilindro, bool salvarEmDisco = true)
    {
        if (cilindro == null) return;

        int indiceProximo = EncontrarIndiceSpawnMaisProximo(cilindro.PontoRespawn.position);
        if (indiceProximo >= 0)
        {
            DefinirSpawnAtual(indiceProximo, salvarEmDisco);
        }
        else
        {
            pontoRespawnOverride = cilindro.PontoRespawn;
        }
    }

    public void RegistrarCilindroConcluido(CilindroTutorialController cilindro)
    {
        if (cilindro == null) return;

        AtivarCheckpoint(cilindro, true);

        if (habilitarSaveELoad)
        {
            SaveSystemLEGO.RegistrarCilindroConcluido(cilindro.IdSave, totalEtapasPara100PorCento);
        }
    }

    public void RegistrarCoracaoColetado(string idCoracao)
    {
        if (!habilitarSaveELoad) return;

        SaveSystemLEGO.RegistrarCoracaoColetado(idCoracao, totalCoracoesDaFase);
    }

    public void MorrerERespawnar(bool quedaNoVazio)
    {
        if (estaRespawnando || estaTrocandoCena) return;

        StartCoroutine(RotinaRespawn(quedaNoVazio));
    }

    public void TeleportarParceiroParaPertoDoPlayer(IdentidadePersonagem parceiro)
    {
        if (parceiro == null) return;

        IdentidadePersonagem controlado = ObterPersonagemControlado();
        Transform referencia = controlado != null ? controlado.transform : ObterPontoRespawnAtual();

        Vector3 destino = referencia.position + referencia.TransformDirection(offsetParceiroNoRespawn);
        destino.y += 0.25f;
        PosicionarPersonagemComFisica(parceiro.transform, destino, referencia.rotation);
    }

    public void CarregarCenaComFade(string nomeCena)
    {
        if (estaTrocandoCena || string.IsNullOrWhiteSpace(nomeCena)) return;

        estaTrocandoCena = true;
        StartCoroutine(RotinaCarregarCena(nomeCena));
    }

    private void DesativarCutsceneInicial()
    {
        DesativarScriptSeguro(scriptCutsceneInicialParaDesativar, desativarObjetoDaCutsceneInicial);

        if (scriptsExtrasParaDesativarNoLoad != null)
        {
            for (int i = 0; i < scriptsExtrasParaDesativarNoLoad.Count; i++)
            {
                DesativarScriptSeguro(scriptsExtrasParaDesativarNoLoad[i], false);
            }
        }
    }

    private void DesativarScriptSeguro(MonoBehaviour script, bool desativarGameObject)
    {
        if (script == null) return;

        script.StopAllCoroutines();
        script.CancelInvoke();
        script.enabled = false;

        if (desativarGameObject && script.gameObject != gameObject)
        {
            script.gameObject.SetActive(false);
        }
    }

    private bool ExisteSaveParaCenaAtual()
    {
        DadosSlotLEGO slot = SaveSystemLEGO.ObterSlotAtivo();
        if (slot == null || !slot.ocupado) return false;

        string cenaAtual = SceneManager.GetActiveScene().name;
        if (!string.Equals(slot.nomeCenaAtual, cenaAtual, System.StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        bool temProgresso = (slot.cilindrosConcluidos != null && slot.cilindrosConcluidos.Count > 0) ||
                            (int.TryParse(slot.ultimoCheckpointId, out int idx) && idx > 0);
        return temProgresso;
    }

    private void AplicarSaveDaCena()
    {
        DadosSlotLEGO slot = SaveSystemLEGO.ObterSlotAtivo();
        if (slot == null || !slot.ocupado) return;

        aplicandoSaveNoMomento = true;

        DesativarCutsceneInicial();
        EsconderHUDTutorialEAtualizarUINoLoad();

        int indiceSalvo = ObterIndiceSpawnDoSlot(slot);
        indiceSpawnAtual = indiceSalvo;

        RestaurarCilindrosPorSave(slot, indiceSalvo);
        AplicarMecanicasLiberadasDoSave(slot, indiceSalvo);

        if (GameplayLockManager.Instance != null)
        {
            GameplayLockManager.Instance.DefinirModoCutscene(false);
        }

        if (CinemaCutsceneController.Instance != null)
        {
            CinemaCutsceneController.Instance.SairModoCutscene();
        }

        if (RokuEspiritualController.Instance != null && RokuEspiritualController.Instance.EstaVisivel)
        {
            RokuEspiritualController.Instance.Desaparecer();
        }

        TeleportarDuplaParaSpawnAtual();

        if (telaFadePreto != null && telaFadePreto.alpha > 0.01f)
        {
            StartCoroutine(RotinaFade(0f, duracaoFadeEntradaRespawn));
        }

        aplicandoSaveNoMomento = false;
    }

    private int ObterIndiceSpawnDoSlot(DadosSlotLEGO slot)
    {
        if (slot != null &&
            int.TryParse(slot.ultimoCheckpointId, out int parsed) &&
            spawnsDaFase != null &&
            spawnsDaFase.Count > 0)
        {
            return Mathf.Clamp(parsed, 0, spawnsDaFase.Count - 1);
        }

        return 0;
    }

    private void EsconderHUDTutorialEAtualizarUINoLoad()
    {
        if (esconderBarraTutorialHUDNoLoad)
        {
            BarraTutorialHUD hud = BarraTutorialHUD.Instance;
            if (hud == null)
            {
                hud = FindFirstObjectByType<BarraTutorialHUD>(FindObjectsInactive.Include);
            }

            if (hud != null)
            {
                hud.StopAllCoroutines();
                hud.DefinirVisibilidadeImediata(false);
            }
        }

        if (objetosHUDTutorialParaEsconderNoLoad != null)
        {
            for (int i = 0; i < objetosHUDTutorialParaEsconderNoLoad.Count; i++)
            {
                if (objetosHUDTutorialParaEsconderNoLoad[i] != null)
                {
                    objetosHUDTutorialParaEsconderNoLoad[i].SetActive(false);
                }
            }
        }

        if (objetosHUDGameplayParaAtivarNoLoad != null)
        {
            for (int i = 0; i < objetosHUDGameplayParaAtivarNoLoad.Count; i++)
            {
                if (objetosHUDGameplayParaAtivarNoLoad[i] != null)
                {
                    objetosHUDGameplayParaAtivarNoLoad[i].SetActive(true);
                }
            }
        }
    }

    private void RestaurarCilindrosPorSave(DadosSlotLEGO slot, int indiceSalvo)
    {
        cilindrosRestauradosNoLoad.Clear();
        bool faseJaConcluida = FaseJaConcluidaNoSave(slot);

        if (cilindrosNaOrdemDaFase != null)
        {
            for (int i = 0; i < cilindrosNaOrdemDaFase.Count; i++)
            {
                CilindroTutorialController cilindro = cilindrosNaOrdemDaFase[i];
                if (cilindro == null || cilindro.SemprePermitirRepetirAposSave) continue;

                if (faseJaConcluida || DeveRestaurarCilindro(cilindro, indiceSalvo))
                {
                    cilindro.RestaurarComoConcluidoPorSave(false);
                    if (!cilindrosRestauradosNoLoad.Contains(cilindro))
                    {
                        cilindrosRestauradosNoLoad.Add(cilindro);
                    }
                }
            }
        }

        CilindroTutorialController[] todosCilindros = FindObjectsByType<CilindroTutorialController>(
            FindObjectsInactive.Include,
            FindObjectsSortMode.None
        );

        for (int i = 0; i < todosCilindros.Length; i++)
        {
            CilindroTutorialController cilindro = todosCilindros[i];
            if (cilindro == null || cilindro.SemprePermitirRepetirAposSave) continue;

            if (faseJaConcluida || DeveRestaurarCilindro(cilindro, indiceSalvo))
            {
                cilindro.RestaurarComoConcluidoPorSave(false);
                if (!cilindrosRestauradosNoLoad.Contains(cilindro))
                {
                    cilindrosRestauradosNoLoad.Add(cilindro);
                }
            }
        }
    }

    private bool FaseJaConcluidaNoSave(DadosSlotLEGO slot)
    {
        if (slot == null) return false;
        if (slot.porcentagemConclusao >= 100) return true;

        if (cilindrosNaOrdemDaFase != null && cilindrosNaOrdemDaFase.Count > 0)
        {
            CilindroTutorialController ultimo = cilindrosNaOrdemDaFase[cilindrosNaOrdemDaFase.Count - 1];
            if (ultimo != null && SaveSystemLEGO.CilindroJaConcluido(ultimo.IdSave))
            {
                return true;
            }
        }

        return false;
    }

    private bool DeveRestaurarCilindro(CilindroTutorialController cilindro, int indiceSalvo)
    {
        if (SaveSystemLEGO.CilindroJaConcluido(cilindro.IdSave))
        {
            return true;
        }

        int indiceSpawnCilindro = EncontrarIndiceSpawnMaisProximo(cilindro.PontoRespawn.position);
        return indiceSalvo > 0 && indiceSpawnCilindro >= 0 && indiceSpawnCilindro < indiceSalvo;
    }

    private void AplicarMecanicasLiberadasDoSave(DadosSlotLEGO slot, int indiceSalvo)
    {
        GameplayLockManager locks = GameplayLockManager.Instance;
        if (locks == null) return;

        bool deveLiberarTudo = (liberarTudoAoAtingirSpawn && indiceSalvo >= indiceSpawnParaLiberarTudo) ||
                               (liberarTudoSeFaseConcluida && FaseJaConcluidaNoSave(slot));

        if (deveLiberarTudo)
        {
            locks.LiberarTudo();
            return;
        }

        if (mecanicasBasicasLiberadasNoLoad != null)
        {
            for (int i = 0; i < mecanicasBasicasLiberadasNoLoad.Count; i++)
            {
                locks.LiberarMecanica(mecanicasBasicasLiberadasNoLoad[i]);
            }
        }

        if (slot != null && slot.mecanicasLiberadas != null)
        {
            for (int i = 0; i < slot.mecanicasLiberadas.Count; i++)
            {
                locks.LiberarMecanica((MecanicaJogo)slot.mecanicasLiberadas[i]);
            }
        }
    }

    private IEnumerator AplicarVisuaisEReforcarSaveAposPrimeiroFrame()
    {
        yield return null;

        aplicandoSaveNoMomento = true;

        DesativarCutsceneInicial();

        DadosSlotLEGO slot = SaveSystemLEGO.ObterSlotAtivo();
        int indiceSalvo = ObterIndiceSpawnDoSlot(slot);
        bool jaPassouDoPortao = restaurarPortaoECaixaAoAtingirSpawn &&
                                (indiceSalvo >= indiceSpawnAposPortao || FaseJaConcluidaNoSave(slot));

        if (reveladoresExtrasNoLoad != null)
        {
            for (int i = 0; i < reveladoresExtrasNoLoad.Count; i++)
            {
                ReveladorFadeEstrada rev = reveladoresExtrasNoLoad[i];
                if (rev == null) continue;
                if (!rev.gameObject.activeSelf) rev.gameObject.SetActive(true);
                if (rev.gameObject.activeInHierarchy) rev.IniciarFadeIn();
            }
        }

        if (elevadoresExtrasNoLoad != null)
        {
            for (int i = 0; i < elevadoresExtrasNoLoad.Count; i++)
            {
                ElevadorObstaculosCutscene elev = elevadoresExtrasNoLoad[i];
                if (elev == null) continue;
                if (!elev.gameObject.activeSelf) elev.gameObject.SetActive(true);
                if (elev.gameObject.activeInHierarchy) elev.IniciarSubida();
            }
        }

        if (montadoresExtrasNoLoad != null)
        {
            for (int i = 0; i < montadoresExtrasNoLoad.Count; i++)
            {
                MontadorPecasCeuCutscene mont = montadoresExtrasNoLoad[i];
                if (mont == null) continue;
                if (!mont.gameObject.activeSelf) mont.gameObject.SetActive(true);
                if (mont.gameObject.activeInHierarchy) mont.IniciarMontagem();
            }
        }

        for (int i = 0; i < cilindrosRestauradosNoLoad.Count; i++)
        {
            if (cilindrosRestauradosNoLoad[i] != null)
            {
                cilindrosRestauradosNoLoad[i].AplicarVisuaisConcluidosPorSave(jaPassouDoPortao);
            }
        }

        if (jaPassouDoPortao)
        {
            if (portaoManivelaDaFase != null)
            {
                portaoManivelaDaFase.RestaurarPortaoAbertoImediato();
            }
            aoRestaurarEstadoPosPortaoNoLoad?.Invoke();
        }

        AplicarMecanicasLiberadasDoSave(slot, indiceSalvo);
        EsconderHUDTutorialEAtualizarUINoLoad();

        bool algumCilindroEmCutscene = false;
        CilindroTutorialController[] cilindros = FindObjectsByType<CilindroTutorialController>(FindObjectsSortMode.None);
        for (int i = 0; i < cilindros.Length; i++)
        {
            if (cilindros[i] == null) continue;
            EstadoCilindroTutorial estado = cilindros[i].EstadoAtual;
            if (estado == EstadoCilindroTutorial.EmCutsceneEntrada ||
                estado == EstadoCilindroTutorial.EmCutsceneConclusao)
            {
                algumCilindroEmCutscene = true;
                break;
            }
        }

        if (!algumCilindroEmCutscene)
        {
            if (GameplayLockManager.Instance != null)
            {
                GameplayLockManager.Instance.DefinirModoCutscene(false);
            }

            if (CinemaCutsceneController.Instance != null)
            {
                CinemaCutsceneController.Instance.SairModoCutscene();
            }
        }

        yield return new WaitForEndOfFrame();

        AplicarMecanicasLiberadasDoSave(slot, indiceSalvo);
        EsconderHUDTutorialEAtualizarUINoLoad();

        aplicandoSaveNoMomento = false;
    }

    private void VerificarEntradaNosSpawns()
    {
        IdentidadePersonagem controlado = ObterPersonagemControlado();
        if (controlado == null) return;

        Vector3 posPlayer = controlado.transform.position;
        int inicioBusca = apenasAvancarOrdem ? indiceSpawnAtual + 1 : 0;

        for (int i = inicioBusca; i < spawnsDaFase.Count; i++)
        {
            Transform spawn = spawnsDaFase[i];
            if (spawn == null) continue;

            if (JogadorEstaNaAreaDoSpawn(spawn, posPlayer))
            {
                DefinirSpawnAtual(i, true);
                return;
            }
        }
    }

    private bool JogadorEstaNaAreaDoSpawn(Transform spawn, Vector3 posPlayer)
    {
        Collider col = spawn.GetComponent<Collider>();
        if (col != null && col.enabled)
        {
            return col.bounds.Contains(posPlayer);
        }

        Vector3 delta = posPlayer - spawn.position;
        if (Mathf.Abs(delta.y) > toleranciaAltura) return false;

        delta.y = 0f;
        return delta.sqrMagnitude <= raioDeteccaoCilindro * raioDeteccaoCilindro;
    }

    private int EncontrarIndiceSpawnMaisProximo(Vector3 posicao)
    {
        if (spawnsDaFase == null || spawnsDaFase.Count == 0) return -1;

        int melhorIndice = -1;
        float menorDistSqr = float.MaxValue;

        for (int i = 0; i < spawnsDaFase.Count; i++)
        {
            if (spawnsDaFase[i] == null) continue;

            float distSqr = (spawnsDaFase[i].position - posicao).sqrMagnitude;
            if (distSqr < menorDistSqr)
            {
                menorDistSqr = distSqr;
                melhorIndice = i;
            }
        }

        return melhorIndice;
    }

    private IEnumerator RotinaRespawn(bool quedaNoVazio)
    {
        estaRespawnando = true;
        ResolverPersonagensSeVazio();

        GameplayLockManager locks = GameplayLockManager.Instance;
        bool cutsceneAnterior = locks != null && locks.EmCutscene;
        if (locks != null)
        {
            locks.DefinirModoCutscene(true);
        }

        IdentidadePersonagem controlado = ObterPersonagemControlado();
        LegoExplosion explosaoControlado = controlado != null ? controlado.GetComponent<LegoExplosion>() : null;
        Rigidbody rbControlado = controlado != null ? controlado.GetComponent<Rigidbody>() : null;
        bool eraKinematic = rbControlado != null && rbControlado.isKinematic;

        bool deveExplodir = quedaNoVazio ? explodirLegoNoVazio : explodirLegoNoCombate;
        if (deveExplodir && explosaoControlado != null)
        {
            if (rbControlado != null)
            {
                rbControlado.linearVelocity = Vector3.zero;
                if (!rbControlado.isKinematic)
                {
                    rbControlado.angularVelocity = Vector3.zero;
                }
                rbControlado.isKinematic = true;
            }

            explosaoControlado.ExplodirParaRespawn();

            float espera = quedaNoVazio ? esperaAposExplosaoVazio : esperaAposExplosaoCombate;
            if (espera > 0f)
            {
                yield return new WaitForSecondsRealtime(espera);
            }
        }
        else if (!quedaNoVazio)
        {
            yield return new WaitForSecondsRealtime(0.35f);
        }

        yield return StartCoroutine(RotinaFade(1f, duracaoFadeSaidaMorte));

        if (rbControlado != null)
        {
            rbControlado.isKinematic = eraKinematic;
        }

        RestaurarCorpoEVidaDaDupla();
        TeleportarDuplaParaSpawnAtual();

        if (pausaPretoRespawn > 0f)
        {
            yield return new WaitForSecondsRealtime(pausaPretoRespawn);
        }

        yield return StartCoroutine(RotinaFade(0f, duracaoFadeEntradaRespawn));

        if (locks != null && !cutsceneAnterior)
        {
            locks.DefinirModoCutscene(false);
        }

        estaRespawnando = false;
    }

    private IEnumerator RotinaCarregarCena(string nomeCena)
    {
        if (GameplayLockManager.Instance != null)
        {
            GameplayLockManager.Instance.DefinirModoCutscene(true);
        }

        yield return StartCoroutine(RotinaFade(1f, duracaoFadeTrocaCena));
        SceneManager.LoadScene(nomeCena);
    }

    private void RestaurarCorpoEVidaDaDupla()
    {
        RestaurarPersonagem(identidadeAang);
        RestaurarPersonagem(identidadeKatara);
    }

    private void RestaurarPersonagem(IdentidadePersonagem id)
    {
        if (id == null) return;

        LegoExplosion explosao = id.GetComponent<LegoExplosion>();
        if (explosao != null)
        {
            explosao.RestaurarCorpoAposRespawn();
        }

        PlayerStatus status = id.GetComponent<PlayerStatus>();
        if (status != null)
        {
            status.RestaurarVidaCompleta();
        }
    }

    private void TeleportarDuplaParaSpawnAtual()
    {
        ResolverPersonagensSeVazio();
        Transform ponto = ObterPontoRespawnAtual();

        IdentidadePersonagem controlado = ObterPersonagemControlado();
        IdentidadePersonagem parceiro = controlado == identidadeAang ? identidadeKatara : identidadeAang;

        if (controlado != null)
        {
            PosicionarPersonagemComFisica(controlado.transform, ponto.position, ponto.rotation);
        }

        if (parceiro != null)
        {
            Vector3 posParceiro = ponto.position + ponto.TransformDirection(offsetParceiroNoRespawn);
            PosicionarPersonagemComFisica(parceiro.transform, posParceiro, ponto.rotation);
        }
    }

    private void PosicionarPersonagemComFisica(Transform alvo, Vector3 posicao, Quaternion rotacao)
    {
        NavMeshAgent agent = alvo.GetComponent<NavMeshAgent>();
        if (agent != null && agent.enabled)
        {
            if (agent.isOnNavMesh)
            {
                agent.ResetPath();
                agent.Warp(posicao);
            }
            agent.velocity = Vector3.zero;
        }

        Rigidbody rb = alvo.GetComponent<Rigidbody>();
        if (rb != null)
        {
            if (!rb.isKinematic)
            {
                rb.linearVelocity = Vector3.zero;
                rb.angularVelocity = Vector3.zero;
            }
            rb.position = posicao;
            rb.rotation = rotacao;
        }

        alvo.position = posicao;
        alvo.rotation = rotacao;
    }

    private Transform ObterPontoRespawnAtual()
    {
        if (pontoRespawnOverride != null) return pontoRespawnOverride;

        if (spawnsDaFase != null && spawnsDaFase.Count > 0)
        {
            int idx = Mathf.Clamp(indiceSpawnAtual, 0, spawnsDaFase.Count - 1);
            if (spawnsDaFase[idx] != null) return spawnsDaFase[idx];
        }

        return transform;
    }

    private IdentidadePersonagem ObterPersonagemControlado()
    {
        if (identidadeAang != null && identidadeAang.isPlayerControlled) return identidadeAang;
        if (identidadeKatara != null && identidadeKatara.isPlayerControlled) return identidadeKatara;
        return identidadeAang != null ? identidadeAang : identidadeKatara;
    }

    private void ResolverPersonagensSeVazio()
    {
        if (identidadeAang != null && identidadeKatara != null) return;

        IdentidadePersonagem[] todos = FindObjectsByType<IdentidadePersonagem>(FindObjectsSortMode.None);
        for (int i = 0; i < todos.Length; i++)
        {
            if (todos[i] == null) continue;

            if (todos[i].idDoPersonagem == PersonagemID.Aang)
            {
                if (identidadeAang == null) identidadeAang = todos[i];
            }
            else
            {
                if (identidadeKatara == null) identidadeKatara = todos[i];
            }
        }
    }

    private IEnumerator RotinaFade(float alphaAlvo, float duracao)
    {
        if (telaFadePreto == null) yield break;

        telaFadePreto.blocksRaycasts = alphaAlvo > 0.01f;

        if (duracao <= 0f)
        {
            telaFadePreto.alpha = alphaAlvo;
            yield break;
        }

        float inicial = telaFadePreto.alpha;
        float tempo = 0f;

        while (tempo < duracao)
        {
            tempo += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(tempo / duracao);
            telaFadePreto.alpha = Mathf.Lerp(inicial, alphaAlvo, Mathf.SmoothStep(0f, 1f, t));
            yield return null;
        }

        telaFadePreto.alpha = alphaAlvo;
        telaFadePreto.blocksRaycasts = alphaAlvo > 0.01f;
    }

    [ContextMenu("Apagar Save do Slot Ativo")]
    private void ContextApagarSaveAtual()
    {
        SaveSystemLEGO.ApagarSlotAtivo();
        Debug.Log("Save do Slot " + SaveSystemLEGO.SlotAtivo + " apagado.");
    }

    [ContextMenu("Testar Respawn Agora")]
    private void ContextTestarRespawn()
    {
        if (!Application.isPlaying) return;
        MorrerERespawnar(true);
    }

    private void OnDrawGizmos()
    {
        if (!mostrarGizmos || spawnsDaFase == null) return;

        for (int i = 0; i < spawnsDaFase.Count; i++)
        {
            Transform spawn = spawnsDaFase[i];
            if (spawn == null) continue;

            bool alcancado = i <= indiceSpawnAtual;
            Gizmos.color = alcancado ? Color.green : Color.yellow;
            Gizmos.DrawWireSphere(spawn.position, 0.5f);
            Gizmos.DrawRay(spawn.position, spawn.forward * 1.8f);

            Collider col = spawn.GetComponent<Collider>();
            if (col != null)
            {
                Gizmos.color = alcancado ? new Color(0.2f, 1f, 0.4f, 0.6f) : new Color(1f, 0.9f, 0.2f, 0.5f);
                Gizmos.DrawWireCube(col.bounds.center, col.bounds.size);
            }
            else
            {
                Gizmos.color = alcancado ? new Color(0.2f, 1f, 0.4f, 0.45f) : new Color(1f, 0.9f, 0.2f, 0.4f);
                Gizmos.DrawWireSphere(spawn.position, raioDeteccaoCilindro);
            }
        }
    }
}