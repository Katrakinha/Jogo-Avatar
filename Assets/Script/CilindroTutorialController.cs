using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Events;

public enum TipoCondicaoCilindro
{
    AndarDistancia,
    Pular,
    MexerCamera,
    TrocarPersonagem,
    Atacar,
    UsarLockOn,
    EventoManual
}

public enum EstadoCilindroTutorial
{
    Aguardando,
    EmCutsceneEntrada,
    EmDesafio,
    AguardandoColetaRecompensa,
    EmCutsceneConclusao,
    Concluido
}

[Serializable]
public class CondicaoDesafioCilindro
{
    public string nomeDescritivo = "Objetivo";
    public TipoCondicaoCilindro tipo = TipoCondicaoCilindro.Pular;
    public string idEventoManual;
    public float metaValor = 1f;
    [SerializeField] private float progressoAtual;
    [SerializeField] private bool concluida;

    public float ProgressoAtual => progressoAtual;
    public bool Concluida => concluida;

    public void Resetar()
    {
        progressoAtual = 0f;
        concluida = false;
    }

    public void AdicionarProgresso(float quantidade)
    {
        if (concluida || quantidade <= 0f) return;

        progressoAtual += quantidade;
        if (progressoAtual >= Mathf.Max(0.01f, metaValor))
        {
            progressoAtual = Mathf.Max(0.01f, metaValor);
            concluida = true;
        }
    }

    public void ConcluirAgora()
    {
        progressoAtual = Mathf.Max(0.01f, metaValor);
        concluida = true;
    }
}

[RequireComponent(typeof(Collider))]
public class CilindroTutorialController : MonoBehaviour
{
    public static CilindroTutorialController UltimoCilindroAlcancado { get; private set; }

    [Header("Identificacao e Ordem")]
    [SerializeField] private string nomeCilindro = "Cilindro 1";
    [SerializeField] private string idSaveCilindro = "";
    [SerializeField] private bool iniciarPorTrigger = true;
    [SerializeField] private bool semprePermitirRepetirAposSave = false;
    [SerializeField] private CilindroTutorialController cilindroAnteriorObrigatorio;
    [SerializeField] private Transform pontoRespawn;
    [SerializeField] private bool usarTempoNaoEscalado = true;

    [Header("Posicionamento dos Personagens na Cutscene (Opcional)")]
    [SerializeField] private Transform pontoAangCutscene;
    [SerializeField] private Transform pontoKataraCutscene;
    [SerializeField] private bool posicionarDuplaNaEntrada = false;
    [SerializeField] private bool posicionarDuplaNaConclusao = true;
    [SerializeField] private bool virarDuplaParaRoku = true;

    [Header("Cutscene de Entrada (Roku Explicando)")]
    [SerializeField] private Transform pontoCameraRoku;
    [SerializeField] private Transform alvoOlharRoku;
    [SerializeField] private bool usarBlendDiretoCinemachineAoEntrar = true;
    [SerializeField] private float tempoBlendEntrada = 0.9f;
    [SerializeField] private Transform pontoRokuNoCilindro;
    [SerializeField] private Transform alvoOlharDoRoku;
    [SerializeField] private bool aparecerRokuNaEntrada = true;
    [SerializeField] private string estadoAnimacaoRokuEntrada;
    [SerializeField] private List<FalaDialogo> falasExplicacao = new List<FalaDialogo>();
    [SerializeField] private ElevadorObstaculosCutscene obstaculosDoDesafio;

    [Header("Mecanicas e HUD Durante o Desafio")]
    [SerializeField] private List<MecanicaJogo> mecanicasLiberadasNoDesafio = new List<MecanicaJogo>();
    [SerializeField] private List<PedidoComandoHUD> comandosHUDDoDesafio = new List<PedidoComandoHUD>();
    [SerializeField] private UnityEvent aoIniciarDesafio;

    [Header("Condicoes para Concluir o Desafio")]
    [SerializeField] private bool exigirTodasCondicoes = true;
    [SerializeField] private List<CondicaoDesafioCilindro> condicoesDesafio = new List<CondicaoDesafioCilindro>();

    [Header("Recompensa (Fragmento de Coracao)")]
    [SerializeField] private ColetavelMeioCoracao coletavelMeioCoracao;
    [SerializeField] private string idCoracaoSave = "";
    [SerializeField] private bool aparecerRokuAoRevelarRecompensa = false;
    [SerializeField] private float pausaAntesDeRevelarRecompensa = 0.25f;
    [SerializeField] private UnityEvent aoGanharMeioCoracao;

    [Header("Cutscene de Conclusao (Roku Pos-Coleta)")]
    [SerializeField] private bool executarCutsceneConclusao = true;
    [SerializeField] private bool aparecerRokuNaConclusao = false;
    [SerializeField] private Transform pontoRokuConclusao;
    [SerializeField] private Transform alvoOlharRokuConclusao;
    [SerializeField] private Transform pontoCameraConclusao;
    [SerializeField] private Transform alvoOlharConclusao;
    [SerializeField] private string estadoAnimacaoRokuConclusao;
    [SerializeField] private List<FalaDialogo> falasConclusao = new List<FalaDialogo>();

    [Header("Coreografia de Montagem (Opcional - 2 Atos)")]
    [SerializeField] private ReveladorFadeEstrada reveladorTrechoSeguinte;
    [SerializeField] private bool esperarFadeEstradaAntesDoAto1 = true;
    [SerializeField] private Transform pontoCameraAto1;
    [SerializeField] private Transform alvoOlharAto1;
    [SerializeField] private float duracaoViagemAto1 = 1.6f;
    [SerializeField] private ElevadorObstaculosCutscene paredesAto1;
    [SerializeField] private MontadorPecasCeuCutscene portaoAto1;
    [SerializeField] private List<FalaDialogo> falasAto1 = new List<FalaDialogo>();
    [SerializeField] private UnityEvent aoConcluirAto1;
    [SerializeField] private Transform pontoCameraAto2;
    [SerializeField] private Transform alvoOlharAto2;
    [SerializeField] private float duracaoViagemAto2 = 1.4f;
    [SerializeField] private ElevadorObstaculosCutscene pilarAto2;
    [SerializeField] private MontadorPecasCeuCutscene caixaGarraAto2;
    [SerializeField] private List<FalaDialogo> falasAto2 = new List<FalaDialogo>();

    [Header("Viagem Para o Proximo Cilindro (Opcional)")]
    [SerializeField] private ElevadorObstaculosCutscene obstaculosProximoTrecho;
    [SerializeField] private Transform pontoCameraProximoCilindro;
    [SerializeField] private Transform alvoOlharProximoCilindro;
    [SerializeField] private float duracaoViagemProximoCilindro = 3.0f;
    [SerializeField] private Transform pontoRokuProximoCilindro;
    [SerializeField] private Transform alvoOlharRokuProximoCilindro;
    [SerializeField] private string estadoAnimacaoRokuProximoCilindro;
    [SerializeField] private List<FalaDialogo> falasRokuProximoCilindro = new List<FalaDialogo>();
    [SerializeField] private bool manterRokuNoProximoCilindro = false;
    [SerializeField] private List<MecanicaJogo> mecanicasLiberadasAposConclusao = new List<MecanicaJogo>();
    [SerializeField] private List<PedidoComandoHUD> comandosHUDAposConclusao = new List<PedidoComandoHUD>();
    [SerializeField] private UnityEvent aoConcluirCilindro;
    [SerializeField] private UnityEvent aoRestaurarConcluidoPorSave;

    [Header("Debug e Gizmos")]
    [SerializeField] private EstadoCilindroTutorial estadoAtual = EstadoCilindroTutorial.Aguardando;
    [SerializeField] private bool mostrarGizmos = true;

    private Coroutine rotinaAtiva;
    private IdentidadePersonagem identidadeAtiva;
    private PlayerMovement movimentoAtivo;
    private PlayerCombat combateAtivo;
    private Vector3 ultimaPosicaoPlayer;
    private Quaternion ultimaRotacaoCamera;
    private bool cameraInicializada;
    private bool estavaAtacando;
    private bool estavaEmLockOn;
    private bool jaRestauradoPorSave;
    private bool visuaisRestauradosPorSave;

    public string IdSave => !string.IsNullOrWhiteSpace(idSaveCilindro) ? idSaveCilindro.Trim() : nomeCilindro.Trim();
    public EstadoCilindroTutorial EstadoAtual => estadoAtual;
    public bool Concluido => estadoAtual == EstadoCilindroTutorial.Concluido;
    public Transform PontoRespawn => pontoRespawn != null ? pontoRespawn : transform;
    public bool SemprePermitirRepetirAposSave => semprePermitirRepetirAposSave;

    private void Awake()
    {
        Collider col = GetComponent<Collider>();
        if (col != null)
        {
            col.isTrigger = true;
            if (!iniciarPorTrigger)
            {
                col.enabled = false;
            }
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (!iniciarPorTrigger) return;
        if (estadoAtual != EstadoCilindroTutorial.Aguardando) return;
        if (!EhJogadorControlado(other)) return;
        if (cilindroAnteriorObrigatorio != null && !cilindroAnteriorObrigatorio.Concluido) return;

        IniciarCilindro();
    }

    private void LateUpdate()
    {
        if (estadoAtual != EstadoCilindroTutorial.EmDesafio) return;
        if (GameplayLockManager.Instance != null && GameplayLockManager.Instance.EmCutscene) return;

        AtualizarProgressoDesafio();
    }

    public void IniciarCilindro()
    {
        if (estadoAtual != EstadoCilindroTutorial.Aguardando) return;

        UltimoCilindroAlcancado = this;

        if (RespawnCheckpointManager.Instance != null)
        {
            RespawnCheckpointManager.Instance.AtivarCheckpoint(this, true);
        }

        if (rotinaAtiva != null)
        {
            StopCoroutine(rotinaAtiva);
        }

        rotinaAtiva = StartCoroutine(RotinaEntradaCilindro());
    }

    public void RestaurarComoConcluidoPorSave(bool executarVisuaisAgora = true)
    {
        if (!jaRestauradoPorSave)
        {
            jaRestauradoPorSave = true;

            if (rotinaAtiva != null)
            {
                StopCoroutine(rotinaAtiva);
                rotinaAtiva = null;
            }

            estadoAtual = EstadoCilindroTutorial.Concluido;

            Collider col = GetComponent<Collider>();
            if (col != null)
            {
                col.enabled = false;
            }

            if (coletavelMeioCoracao != null)
            {
                coletavelMeioCoracao.gameObject.SetActive(false);
            }

            GameplayLockManager locks = GameplayLockManager.Instance;
            LiberarListaMecanicas(locks, mecanicasLiberadasNoDesafio, false);
            LiberarListaMecanicas(locks, mecanicasLiberadasAposConclusao, false);
        }

        if (executarVisuaisAgora)
        {
            AplicarVisuaisConcluidosPorSave();
        }
    }

    public void AplicarVisuaisConcluidosPorSave(bool pularCaixaGarra = false)
{
    if (visuaisRestauradosPorSave) return;
    visuaisRestauradosPorSave = true;

    ExecutarReveladorSeguro(reveladorTrechoSeguinte);
    ExecutarElevadorSeguro(obstaculosDoDesafio);
    ExecutarElevadorSeguro(paredesAto1);
    ExecutarMontadorSeguro(portaoAto1);
    ExecutarElevadorSeguro(pilarAto2);
    if (!pularCaixaGarra)
    {
        ExecutarMontadorSeguro(caixaGarraAto2);
    }
    ExecutarElevadorSeguro(obstaculosProximoTrecho);

    aoRestaurarConcluidoPorSave?.Invoke();
}

    public void RegistrarProgressoManual(string idEvento, float quantidade = 1f)
    {
        if (estadoAtual != EstadoCilindroTutorial.EmDesafio) return;

        bool alterou = false;

        for (int i = 0; i < condicoesDesafio.Count; i++)
        {
            CondicaoDesafioCilindro condicao = condicoesDesafio[i];
            if (condicao == null || condicao.Concluida) continue;
            if (condicao.tipo != TipoCondicaoCilindro.EventoManual) continue;

            bool idBate = string.IsNullOrWhiteSpace(condicao.idEventoManual) ||
                          string.Equals(condicao.idEventoManual.Trim(), idEvento?.Trim(), StringComparison.OrdinalIgnoreCase);

            if (idBate)
            {
                condicao.AdicionarProgresso(quantidade);
                alterou = true;
            }
        }

        if (alterou)
        {
            VerificarConclusaoDasCondicoes();
        }
    }

    public void ConcluirDesafioManualmente()
    {
        if (estadoAtual != EstadoCilindroTutorial.EmDesafio) return;

        for (int i = 0; i < condicoesDesafio.Count; i++)
        {
            if (condicoesDesafio[i] != null)
            {
                condicoesDesafio[i].ConcluirAgora();
            }
        }

        IniciarEtapaRecompensa();
    }

    public void NotificarRecompensaColetada()
    {
        if (estadoAtual != EstadoCilindroTutorial.AguardandoColetaRecompensa) return;

        string idCoracao = !string.IsNullOrWhiteSpace(idCoracaoSave)
            ? idCoracaoSave.Trim()
            : IdSave + "_coracao";

        if (RespawnCheckpointManager.Instance != null)
        {
            RespawnCheckpointManager.Instance.RegistrarCoracaoColetado(idCoracao);
        }
        else
        {
            SaveSystemLEGO.RegistrarCoracaoColetado(idCoracao);
        }

        aoGanharMeioCoracao?.Invoke();

        if (rotinaAtiva != null)
        {
            StopCoroutine(rotinaAtiva);
        }

        rotinaAtiva = StartCoroutine(RotinaConclusaoCilindro());
    }

    private void ExecutarReveladorSeguro(ReveladorFadeEstrada revelador)
    {
        if (revelador == null) return;
        if (!revelador.gameObject.activeSelf) revelador.gameObject.SetActive(true);
        if (revelador.gameObject.activeInHierarchy) revelador.IniciarFadeIn();
    }

    private void ExecutarElevadorSeguro(ElevadorObstaculosCutscene elevador)
    {
        if (elevador == null) return;
        if (!elevador.gameObject.activeSelf) elevador.gameObject.SetActive(true);
        if (elevador.gameObject.activeInHierarchy) elevador.IniciarSubida();
    }

    private void ExecutarMontadorSeguro(MontadorPecasCeuCutscene montador)
    {
        if (montador == null) return;
        if (!montador.gameObject.activeSelf) montador.gameObject.SetActive(true);
        if (montador.gameObject.activeInHierarchy) montador.IniciarMontagem();
    }

    private IEnumerator RotinaEntradaCilindro()
    {
        estadoAtual = EstadoCilindroTutorial.EmCutsceneEntrada;

        CinemaCutsceneController cinema = CinemaCutsceneController.Instance;
        RokuEspiritualController roku = RokuEspiritualController.Instance;
        DialogoCutsceneController dialogo = DialogoCutsceneController.Instance;
        GameplayLockManager locks = GameplayLockManager.Instance;
        BarraTutorialHUD hud = BarraTutorialHUD.Instance;

        if (hud != null)
        {
            hud.DefinirVisibilidadeImediata(false);
        }

        bool temCutsceneEntrada = pontoCameraRoku != null ||
                                  (aparecerRokuNaEntrada && pontoRokuNoCilindro != null) ||
                                  (falasExplicacao != null && falasExplicacao.Count > 0) ||
                                  obstaculosDoDesafio != null;

        if (temCutsceneEntrada)
        {
            if (cinema != null)
            {
                if (pontoCameraRoku != null && usarBlendDiretoCinemachineAoEntrar)
                {
                    cinema.PosicionarCameraImediato(pontoCameraRoku, alvoOlharRoku);
                }

                cinema.EntrarModoCutscene(true, true);

                if (posicionarDuplaNaEntrada)
                {
                    PosicionarDuplaParaCutscene(pontoRokuNoCilindro);
                }

                if (pontoCameraRoku != null)
                {
                    if (usarBlendDiretoCinemachineAoEntrar)
                    {
                        if (tempoBlendEntrada > 0f)
                        {
                            yield return EsperarSegundos(tempoBlendEntrada);
                        }
                    }
                    else
                    {
                        yield return cinema.MoverCameraPara(pontoCameraRoku, alvoOlharRoku, tempoBlendEntrada);
                    }
                }
            }
            else if (locks != null)
            {
                locks.DefinirModoCutscene(true);
                if (posicionarDuplaNaEntrada)
                {
                    PosicionarDuplaParaCutscene(pontoRokuNoCilindro);
                }
            }

            if (roku != null && pontoRokuNoCilindro != null && aparecerRokuNaEntrada)
            {
                Coroutine fadeRoku = roku.AparecerEm(pontoRokuNoCilindro, alvoOlharDoRoku);

                if (dialogo != null && !string.IsNullOrWhiteSpace(estadoAnimacaoRokuEntrada))
                {
                    dialogo.TocarAnimacaoRoku(estadoAnimacaoRokuEntrada);
                }

                yield return fadeRoku;
            }
            else if (dialogo != null && !string.IsNullOrWhiteSpace(estadoAnimacaoRokuEntrada))
            {
                dialogo.TocarAnimacaoRoku(estadoAnimacaoRokuEntrada);
            }

            if (dialogo != null && falasExplicacao != null && falasExplicacao.Count > 0)
            {
                yield return dialogo.ReproduzirDialogo(falasExplicacao);
            }

            if (obstaculosDoDesafio != null)
            {
                yield return obstaculosDoDesafio.IniciarSubida();
            }

            if (dialogo != null)
            {
                dialogo.RestaurarTodasAnimacoesParaIdle();
            }

            LiberarListaMecanicas(locks, mecanicasLiberadasNoDesafio, true);

            if (cinema != null)
            {
                cinema.SairModoCutscene();
            }
            else if (locks != null)
            {
                locks.DefinirModoCutscene(false);
            }
        }
        else
        {
            LiberarListaMecanicas(locks, mecanicasLiberadasNoDesafio, true);
        }

        if (hud != null && comandosHUDDoDesafio != null && comandosHUDDoDesafio.Count > 0)
        {
            hud.MostrarComandos(comandosHUDDoDesafio);
        }

        PrepararMonitoramentoDesafio();
        estadoAtual = EstadoCilindroTutorial.EmDesafio;
        rotinaAtiva = null;

        aoIniciarDesafio?.Invoke();

        if (condicoesDesafio == null || condicoesDesafio.Count == 0)
        {
            IniciarEtapaRecompensa();
        }
    }

    private void PrepararMonitoramentoDesafio()
    {
        for (int i = 0; i < condicoesDesafio.Count; i++)
        {
            if (condicoesDesafio[i] != null)
            {
                condicoesDesafio[i].Resetar();
            }
        }

        AtualizarReferenciaPlayerAtivo();
        ultimaPosicaoPlayer = identidadeAtiva != null ? identidadeAtiva.transform.position : Vector3.zero;
        estavaAtacando = combateAtivo != null && combateAtivo.isAttacking;
        estavaEmLockOn = identidadeAtiva != null && LockOnSystem.Instancia != null && LockOnSystem.Instancia.EstaAtivoParaPersonagem(identidadeAtiva);

        if (Camera.main != null)
        {
            ultimaRotacaoCamera = Camera.main.transform.rotation;
            cameraInicializada = true;
        }
        else
        {
            cameraInicializada = false;
        }
    }

    private void AtualizarProgressoDesafio()
    {
        IdentidadePersonagem anterior = identidadeAtiva;
        AtualizarReferenciaPlayerAtivo();

        bool trocouPersonagem = anterior != null && identidadeAtiva != null && anterior != identidadeAtiva;

        float distanciaAndada = 0f;
        if (identidadeAtiva != null)
        {
            if (trocouPersonagem)
            {
                ultimaPosicaoPlayer = identidadeAtiva.transform.position;
            }
            else
            {
                Vector3 delta = identidadeAtiva.transform.position - ultimaPosicaoPlayer;
                delta.y = 0f;
                distanciaAndada = delta.magnitude;
                ultimaPosicaoPlayer = identidadeAtiva.transform.position;
            }
        }

        bool pulouNesteFrame = movimentoAtivo != null && (movimentoAtivo.didJump || movimentoAtivo.didDoubleJump);

        float anguloCamera = 0f;
        if (Camera.main != null)
        {
            if (!cameraInicializada)
            {
                ultimaRotacaoCamera = Camera.main.transform.rotation;
                cameraInicializada = true;
            }
            else
            {
                anguloCamera = Quaternion.Angle(ultimaRotacaoCamera, Camera.main.transform.rotation);
                ultimaRotacaoCamera = Camera.main.transform.rotation;
            }
        }

        bool atacandoAgora = combateAtivo != null && combateAtivo.isAttacking;
        bool iniciouAtaque = atacandoAgora && !estavaAtacando;
        estavaAtacando = atacandoAgora;

        bool lockOnAgora = identidadeAtiva != null && LockOnSystem.Instancia != null && LockOnSystem.Instancia.EstaAtivoParaPersonagem(identidadeAtiva);
        bool ativouLockOn = lockOnAgora && !estavaEmLockOn;
        estavaEmLockOn = lockOnAgora;

        for (int i = 0; i < condicoesDesafio.Count; i++)
        {
            CondicaoDesafioCilindro condicao = condicoesDesafio[i];
            if (condicao == null || condicao.Concluida) continue;

            switch (condicao.tipo)
            {
                case TipoCondicaoCilindro.AndarDistancia:
                    if (distanciaAndada > 0.001f) condicao.AdicionarProgresso(distanciaAndada);
                    break;

                case TipoCondicaoCilindro.Pular:
                    if (pulouNesteFrame) condicao.AdicionarProgresso(1f);
                    break;

                case TipoCondicaoCilindro.MexerCamera:
                    if (anguloCamera > 0.1f) condicao.AdicionarProgresso(anguloCamera);
                    break;

                case TipoCondicaoCilindro.TrocarPersonagem:
                    if (trocouPersonagem) condicao.AdicionarProgresso(1f);
                    break;

                case TipoCondicaoCilindro.Atacar:
                    if (iniciouAtaque) condicao.AdicionarProgresso(1f);
                    break;

                case TipoCondicaoCilindro.UsarLockOn:
                    if (ativouLockOn) condicao.AdicionarProgresso(1f);
                    break;
            }
        }

        VerificarConclusaoDasCondicoes();
    }

    private void VerificarConclusaoDasCondicoes()
    {
        if (condicoesDesafio == null || condicoesDesafio.Count == 0)
        {
            IniciarEtapaRecompensa();
            return;
        }

        bool terminou = exigirTodasCondicoes;

        for (int i = 0; i < condicoesDesafio.Count; i++)
        {
            if (condicoesDesafio[i] == null) continue;

            if (exigirTodasCondicoes && !condicoesDesafio[i].Concluida)
            {
                terminou = false;
                break;
            }

            if (!exigirTodasCondicoes && condicoesDesafio[i].Concluida)
            {
                terminou = true;
                break;
            }
        }

        if (terminou)
        {
            IniciarEtapaRecompensa();
        }
    }

    private void IniciarEtapaRecompensa()
    {
        if (estadoAtual != EstadoCilindroTutorial.EmDesafio) return;

        if (rotinaAtiva != null)
        {
            StopCoroutine(rotinaAtiva);
        }

        rotinaAtiva = StartCoroutine(RotinaRecompensa());
    }

    private IEnumerator RotinaRecompensa()
    {
        estadoAtual = EstadoCilindroTutorial.AguardandoColetaRecompensa;

        if (pausaAntesDeRevelarRecompensa > 0f)
        {
            yield return EsperarSegundos(pausaAntesDeRevelarRecompensa);
        }

        if (aparecerRokuAoRevelarRecompensa && RokuEspiritualController.Instance != null)
        {
            Transform pontoAlvo = pontoRokuConclusao != null ? pontoRokuConclusao : pontoRokuNoCilindro;
            Transform olharAlvo = alvoOlharRokuConclusao != null ? alvoOlharRokuConclusao : alvoOlharDoRoku;

            if (pontoAlvo != null)
            {
                yield return RokuEspiritualController.Instance.AparecerEm(pontoAlvo, olharAlvo);
            }
        }

        if (coletavelMeioCoracao != null)
        {
            coletavelMeioCoracao.RevelarParaColeta(this);
            rotinaAtiva = null;
        }
        else
        {
            aoGanharMeioCoracao?.Invoke();
            rotinaAtiva = StartCoroutine(RotinaConclusaoCilindro());
        }
    }

    private IEnumerator RotinaConclusaoCilindro()
    {
        estadoAtual = EstadoCilindroTutorial.EmCutsceneConclusao;

        CinemaCutsceneController cinema = CinemaCutsceneController.Instance;
        RokuEspiritualController roku = RokuEspiritualController.Instance;
        DialogoCutsceneController dialogo = DialogoCutsceneController.Instance;
        GameplayLockManager locks = GameplayLockManager.Instance;
        BarraTutorialHUD hud = BarraTutorialHUD.Instance;

        if (executarCutsceneConclusao)
        {
            if (hud != null)
            {
                hud.DefinirVisibilidadeImediata(false);
            }

            Transform camAlvo = pontoCameraConclusao != null ? pontoCameraConclusao : pontoCameraRoku;
            Transform olharAlvo = alvoOlharConclusao != null ? alvoOlharConclusao : alvoOlharRoku;
            Transform pontoRokuRef = pontoRokuConclusao != null ? pontoRokuConclusao : pontoRokuNoCilindro;

            if (cinema != null)
            {
                if (camAlvo != null)
                {
                    cinema.PosicionarCameraImediato(camAlvo, olharAlvo);
                }

                cinema.EntrarModoCutscene(true, true);

                if (posicionarDuplaNaConclusao)
                {
                    PosicionarDuplaParaCutscene(pontoRokuRef);
                }

                if (camAlvo != null && tempoBlendEntrada > 0f)
                {
                    yield return EsperarSegundos(tempoBlendEntrada);
                }
            }
            else if (locks != null)
            {
                locks.DefinirModoCutscene(true);
                if (posicionarDuplaNaConclusao)
                {
                    PosicionarDuplaParaCutscene(pontoRokuRef);
                }
            }

            if (aparecerRokuNaConclusao && roku != null)
            {
                Transform olharRoku = alvoOlharRokuConclusao != null ? alvoOlharRokuConclusao : alvoOlharDoRoku;

                if (pontoRokuRef != null && !roku.EstaVisivel)
                {
                    yield return roku.AparecerEm(pontoRokuRef, olharRoku);
                }
            }

            if (dialogo != null && !string.IsNullOrWhiteSpace(estadoAnimacaoRokuConclusao))
            {
                dialogo.TocarAnimacaoRoku(estadoAnimacaoRokuConclusao);
            }

            if (dialogo != null && falasConclusao != null && falasConclusao.Count > 0)
            {
                yield return dialogo.ReproduzirDialogo(falasConclusao);
            }

            Coroutine rotinaFadeEstrada = null;
            if (reveladorTrechoSeguinte != null)
            {
                rotinaFadeEstrada = reveladorTrechoSeguinte.IniciarFadeIn();
            }

            bool temAto1 = pontoCameraAto1 != null ||
                           paredesAto1 != null ||
                           portaoAto1 != null ||
                           (falasAto1 != null && falasAto1.Count > 0) ||
                           (aoConcluirAto1 != null && aoConcluirAto1.GetPersistentEventCount() > 0);

            if (temAto1)
            {
                if (cinema != null && pontoCameraAto1 != null)
                {
                    yield return cinema.MoverCameraPara(pontoCameraAto1, alvoOlharAto1, duracaoViagemAto1);
                }

                if (esperarFadeEstradaAntesDoAto1 && rotinaFadeEstrada != null)
                {
                    yield return rotinaFadeEstrada;
                    rotinaFadeEstrada = null;
                }

                Coroutine rotinaParedes = paredesAto1 != null ? paredesAto1.IniciarSubida() : null;
                Coroutine rotinaPortao = portaoAto1 != null ? portaoAto1.IniciarMontagem() : null;

                if (dialogo != null && falasAto1 != null && falasAto1.Count > 0)
                {
                    yield return dialogo.ReproduzirDialogo(falasAto1);
                }

                if (rotinaParedes != null) yield return rotinaParedes;
                if (rotinaPortao != null) yield return rotinaPortao;

                if (rotinaFadeEstrada != null)
                {
                    yield return rotinaFadeEstrada;
                    rotinaFadeEstrada = null;
                }

                aoConcluirAto1?.Invoke();
            }
            else if (esperarFadeEstradaAntesDoAto1 && rotinaFadeEstrada != null)
            {
                yield return rotinaFadeEstrada;
                rotinaFadeEstrada = null;
            }

            bool temAto2 = pontoCameraAto2 != null || pilarAto2 != null || caixaGarraAto2 != null || (falasAto2 != null && falasAto2.Count > 0);
            if (temAto2)
            {
                if (cinema != null && pontoCameraAto2 != null)
                {
                    yield return cinema.MoverCameraPara(pontoCameraAto2, alvoOlharAto2, duracaoViagemAto2);
                }

                Coroutine rotinaPilar = pilarAto2 != null ? pilarAto2.IniciarSubida() : null;
                Coroutine rotinaCaixaGarra = caixaGarraAto2 != null ? caixaGarraAto2.IniciarMontagem() : null;

                if (dialogo != null && falasAto2 != null && falasAto2.Count > 0)
                {
                    yield return dialogo.ReproduzirDialogo(falasAto2);
                }

                if (rotinaPilar != null) yield return rotinaPilar;
                if (rotinaCaixaGarra != null) yield return rotinaCaixaGarra;
            }

            if (rotinaFadeEstrada != null)
            {
                yield return rotinaFadeEstrada;
            }

            bool temViagemProximoCilindro = obstaculosProximoTrecho != null || pontoCameraProximoCilindro != null || pontoRokuProximoCilindro != null;

            if (temViagemProximoCilindro)
            {
                if (roku != null && roku.EstaVisivel)
                {
                    yield return roku.Desaparecer();
                }

                if (obstaculosProximoTrecho != null)
                {
                    obstaculosProximoTrecho.IniciarSubida();
                }

                if (cinema != null && pontoCameraProximoCilindro != null)
                {
                    yield return cinema.MoverCameraPara(pontoCameraProximoCilindro, alvoOlharProximoCilindro, duracaoViagemProximoCilindro);
                }

                if (roku != null && pontoRokuProximoCilindro != null)
                {
                    Coroutine fadeRokuProximo = roku.AparecerEm(pontoRokuProximoCilindro, alvoOlharRokuProximoCilindro);

                    if (dialogo != null && !string.IsNullOrWhiteSpace(estadoAnimacaoRokuProximoCilindro))
                    {
                        dialogo.TocarAnimacaoRoku(estadoAnimacaoRokuProximoCilindro);
                    }

                    yield return fadeRokuProximo;
                }

                if (dialogo != null && falasRokuProximoCilindro != null && falasRokuProximoCilindro.Count > 0)
                {
                    yield return dialogo.ReproduzirDialogo(falasRokuProximoCilindro);
                }
            }

            if (!manterRokuNoProximoCilindro && roku != null && roku.EstaVisivel)
            {
                yield return roku.Desaparecer();
            }

            if (dialogo != null)
            {
                dialogo.RestaurarTodasAnimacoesParaIdle();
            }

            LiberarListaMecanicas(locks, mecanicasLiberadasAposConclusao, true);

            if (cinema != null)
            {
                cinema.SairModoCutscene();
            }
            else if (locks != null)
            {
                locks.DefinirModoCutscene(false);
            }
        }
        else
        {
            if (reveladorTrechoSeguinte != null) reveladorTrechoSeguinte.IniciarFadeIn();
            if (paredesAto1 != null) paredesAto1.IniciarSubida();
            if (portaoAto1 != null) portaoAto1.IniciarMontagem();
            aoConcluirAto1?.Invoke();
            if (pilarAto2 != null) pilarAto2.IniciarSubida();
            if (caixaGarraAto2 != null) caixaGarraAto2.IniciarMontagem();
            if (obstaculosProximoTrecho != null) obstaculosProximoTrecho.IniciarSubida();

            LiberarListaMecanicas(locks, mecanicasLiberadasAposConclusao, true);
        }

        if (hud != null)
        {
            if (comandosHUDAposConclusao != null && comandosHUDAposConclusao.Count > 0)
            {
                hud.MostrarComandos(comandosHUDAposConclusao);
            }
            else
            {
                hud.DefinirVisibilidadeImediata(false);
            }
        }

        estadoAtual = EstadoCilindroTutorial.Concluido;
        rotinaAtiva = null;

        if (RespawnCheckpointManager.Instance != null)
        {
            RespawnCheckpointManager.Instance.RegistrarCilindroConcluido(this);
        }
        else
        {
            SaveSystemLEGO.RegistrarCilindroConcluido(IdSave, 4);
        }

        aoConcluirCilindro?.Invoke();
    }

    private void PosicionarDuplaParaCutscene(Transform alvoOlharOpcional)
    {
        if (pontoAangCutscene == null && pontoKataraCutscene == null) return;

        IdentidadePersonagem[] personagens = FindObjectsByType<IdentidadePersonagem>(FindObjectsSortMode.None);
        for (int i = 0; i < personagens.Length; i++)
        {
            IdentidadePersonagem p = personagens[i];
            if (p == null || !p.gameObject.activeInHierarchy) continue;

            Transform destino = p.idDoPersonagem == PersonagemID.Aang
                ? pontoAangCutscene
                : pontoKataraCutscene;

            if (destino == null) continue;

            Quaternion rotacaoAlvo = destino.rotation;
            if (virarDuplaParaRoku && alvoOlharOpcional != null)
            {
                Vector3 dir = alvoOlharOpcional.position - destino.position;
                dir.y = 0f;
                if (dir.sqrMagnitude > 0.01f)
                {
                    rotacaoAlvo = Quaternion.LookRotation(dir.normalized);
                }
            }

            PosicionarPersonagemSeguro(p.transform, destino.position, rotacaoAlvo);
        }
    }

    private void PosicionarPersonagemSeguro(Transform alvo, Vector3 posicao, Quaternion rotacao)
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

    private void LiberarListaMecanicas(GameplayLockManager locks, List<MecanicaJogo> lista, bool salvarNoSlot)
    {
        if (locks == null || lista == null) return;

        for (int i = 0; i < lista.Count; i++)
        {
            locks.LiberarMecanica(lista[i]);
            if (salvarNoSlot)
            {
                SaveSystemLEGO.RegistrarMecanicaLiberada(lista[i]);
            }
        }
    }

    private void AtualizarReferenciaPlayerAtivo()
    {
        if (identidadeAtiva != null && identidadeAtiva.isPlayerControlled && identidadeAtiva.gameObject.activeInHierarchy)
        {
            return;
        }

        IdentidadePersonagem[] personagens = FindObjectsByType<IdentidadePersonagem>(FindObjectsSortMode.None);
        for (int i = 0; i < personagens.Length; i++)
        {
            if (personagens[i] != null && personagens[i].isPlayerControlled && personagens[i].gameObject.activeInHierarchy)
            {
                identidadeAtiva = personagens[i];
                movimentoAtivo = identidadeAtiva.GetComponent<PlayerMovement>();
                combateAtivo = identidadeAtiva.GetComponent<PlayerCombat>();
                return;
            }
        }
    }

    private bool EhJogadorControlado(Collider other)
    {
        IdentidadePersonagem id = other.GetComponentInParent<IdentidadePersonagem>();
        if (id != null)
        {
            return id.isPlayerControlled;
        }

        return other.CompareTag("Player");
    }

    private IEnumerator EsperarSegundos(float segundos)
    {
        float tempo = 0f;
        while (tempo < segundos)
        {
            tempo += usarTempoNaoEscalado ? Time.unscaledDeltaTime : Time.deltaTime;
            yield return null;
        }
    }

    [ContextMenu("Forcar Inicio do Cilindro")]
    private void ContextForcarInicio()
    {
        if (!Application.isPlaying) return;
        IniciarCilindro();
    }

    [ContextMenu("Forcar Conclusao do Desafio")]
    private void ContextForcarConclusaoDesafio()
    {
        if (!Application.isPlaying) return;
        ConcluirDesafioManualmente();
    }

    private void OnDrawGizmosSelected()
    {
        if (!mostrarGizmos) return;

        Collider col = GetComponent<Collider>();
        if (col != null && iniciarPorTrigger)
        {
            Gizmos.color = new Color(0.2f, 0.95f, 1f, 0.28f);
            Gizmos.matrix = transform.localToWorldMatrix;

            if (col is BoxCollider box)
            {
                Gizmos.DrawCube(box.center, box.size);
                Gizmos.color = Color.cyan;
                Gizmos.DrawWireCube(box.center, box.size);
            }
            else if (col is SphereCollider sphere)
            {
                Gizmos.DrawSphere(sphere.center, sphere.radius);
                Gizmos.color = Color.cyan;
                Gizmos.DrawWireSphere(sphere.center, sphere.radius);
            }

            Gizmos.matrix = Matrix4x4.identity;
        }

        if (pontoRespawn != null)
        {
            Gizmos.color = Color.green;
            Gizmos.DrawWireSphere(pontoRespawn.position, 0.4f);
            Gizmos.DrawRay(pontoRespawn.position, pontoRespawn.forward * 1.5f);
        }

        if (pontoAangCutscene != null)
        {
            Gizmos.color = new Color(1f, 0.65f, 0.1f, 0.95f);
            Gizmos.DrawWireSphere(pontoAangCutscene.position, 0.38f);
            Gizmos.DrawRay(pontoAangCutscene.position, pontoAangCutscene.forward * 1.4f);
        }

        if (pontoKataraCutscene != null)
        {
            Gizmos.color = new Color(0.2f, 0.6f, 1f, 0.95f);
            Gizmos.DrawWireSphere(pontoKataraCutscene.position, 0.38f);
            Gizmos.DrawRay(pontoKataraCutscene.position, pontoKataraCutscene.forward * 1.4f);
        }

        if (pontoRokuConclusao != null)
        {
            Gizmos.color = new Color(0.35f, 0.85f, 1f, 0.9f);
            Gizmos.DrawWireSphere(pontoRokuConclusao.position, 0.45f);
            if (alvoOlharRokuConclusao != null) Gizmos.DrawLine(pontoRokuConclusao.position, alvoOlharRokuConclusao.position);
        }

        Transform ultimoCam = pontoCameraConclusao != null ? pontoCameraConclusao : pontoCameraRoku;

        if (pontoCameraRoku != null)
        {
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireSphere(pontoCameraRoku.position, 0.35f);
            if (alvoOlharRoku != null) Gizmos.DrawLine(pontoCameraRoku.position, alvoOlharRoku.position);
        }

        if (pontoCameraAto1 != null)
        {
            Gizmos.color = new Color(1f, 0.55f, 0.1f, 0.9f);
            Gizmos.DrawWireSphere(pontoCameraAto1.position, 0.35f);
            if (ultimoCam != null) Gizmos.DrawLine(ultimoCam.position, pontoCameraAto1.position);
            if (alvoOlharAto1 != null) Gizmos.DrawLine(pontoCameraAto1.position, alvoOlharAto1.position);
            ultimoCam = pontoCameraAto1;
        }

        if (pontoCameraAto2 != null)
        {
            Gizmos.color = new Color(0.25f, 1f, 0.55f, 0.9f);
            Gizmos.DrawWireSphere(pontoCameraAto2.position, 0.35f);
            if (ultimoCam != null) Gizmos.DrawLine(ultimoCam.position, pontoCameraAto2.position);
            if (alvoOlharAto2 != null) Gizmos.DrawLine(pontoCameraAto2.position, alvoOlharAto2.position);
            ultimoCam = pontoCameraAto2;
        }

        if (pontoCameraProximoCilindro != null)
        {
            Gizmos.color = new Color(1f, 0.45f, 0.9f, 0.85f);
            Gizmos.DrawWireSphere(pontoCameraProximoCilindro.position, 0.35f);
            if (ultimoCam != null) Gizmos.DrawLine(ultimoCam.position, pontoCameraProximoCilindro.position);
        }

        if (coletavelMeioCoracao != null)
        {
            Gizmos.color = new Color(1f, 0.25f, 0.4f, 0.9f);
            Gizmos.DrawLine(transform.position, coletavelMeioCoracao.transform.position);
        }
    }
}