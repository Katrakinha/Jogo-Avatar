using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(Collider))]
public class TutorialPuzzleKataraHUD : MonoBehaviour
{
    private enum EtapaTutorialKatara
    {
        Nenhuma,
        Oculto,
        TrocarParaKatara,
        AtivarDobraAgua,
        MirarGancho,
        LancarChicote,
        PuxarGancho,
        ConstruirManivela,
        TrocarParaAang,
        GirarManivela,
        Concluido
    }

    [Header("Referencias de Personagens e Puzzle")]
    [SerializeField] private IdentidadePersonagem identidadeAang;
    [SerializeField] private IdentidadePersonagem identidadeKatara;
    [SerializeField] private PlayerWaterHook waterHookKatara;
    [SerializeField] private GanchoModular ganchoModular;
    [SerializeField] private LegoBuilder legoBuilderManivela;
    [SerializeField] private PortaoManivela portaoManivela;

    [Header("Regras de Exibicao")]
    [SerializeField] private bool ativarAoIniciar = false;
    [SerializeField] private float tempoExibicaoTrocaInicial = 6f;
    [SerializeField] private bool exigirKataraParaEtapasGancho = true;
    [SerializeField] private bool exigirAangParaManivela = true;

    [Header("Comandos HUD Por Etapa")]
    [SerializeField] private List<PedidoComandoHUD> comandosTrocarParaKatara = new List<PedidoComandoHUD>();
    [SerializeField] private List<PedidoComandoHUD> comandosAtivarDobraAgua = new List<PedidoComandoHUD>();
    [SerializeField] private List<PedidoComandoHUD> comandosMirarGancho = new List<PedidoComandoHUD>();
    [SerializeField] private List<PedidoComandoHUD> comandosLancarChicote = new List<PedidoComandoHUD>();
    [SerializeField] private List<PedidoComandoHUD> comandosPuxarGancho = new List<PedidoComandoHUD>();
    [SerializeField] private List<PedidoComandoHUD> comandosConstruirManivela = new List<PedidoComandoHUD>();
    [SerializeField] private List<PedidoComandoHUD> comandosTrocarParaAang = new List<PedidoComandoHUD>();
    [SerializeField] private List<PedidoComandoHUD> comandosGirarManivela = new List<PedidoComandoHUD>();

    [Header("Debug e Gizmos")]
    [SerializeField] private EtapaTutorialKatara etapaAtual = EtapaTutorialKatara.Nenhuma;
    [SerializeField] private bool mostrarGizmos = true;

    private bool tutorialAtivo;
    private bool tutorialConcluido;
    private bool pisouNaArena;
    private bool portaoJaAbriu;
    private float timerTrocaInicial;

    private void Awake()
    {
        Collider col = GetComponent<Collider>();
        if (col != null)
        {
            col.isTrigger = true;
        }

        ResolverReferenciasAutomaticas();
    }

    private void OnEnable()
    {
        if (portaoManivela != null)
        {
            portaoManivela.aoAbrirPortao.AddListener(AoPortaoAberto);
        }
    }

    private void OnDisable()
    {
        if (portaoManivela != null)
        {
            portaoManivela.aoAbrirPortao.RemoveListener(AoPortaoAberto);
        }
    }

    private void Start()
    {
        if (ativarAoIniciar)
        {
            AtivarTutorial();
        }
    }

    public void AtivarTutorial()
    {
        if (tutorialConcluido) return;

        ResolverReferenciasAutomaticas();
        tutorialAtivo = true;
        timerTrocaInicial = 0f;
        etapaAtual = EtapaTutorialKatara.Nenhuma;
        AtualizarEtapaHUD();
    }

    public void FinalizarTutorial()
    {
        if (tutorialConcluido) return;

        tutorialConcluido = true;
        tutorialAtivo = false;
        etapaAtual = EtapaTutorialKatara.Concluido;

        if (BarraTutorialHUD.Instance != null)
        {
            BarraTutorialHUD.Instance.EsconderBarra();
        }
    }

    private void AoPortaoAberto()
    {
        portaoJaAbriu = true;
        if (tutorialAtivo)
        {
            FinalizarTutorial();
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        IdentidadePersonagem id = other.GetComponentInParent<IdentidadePersonagem>();
        bool ehPlayer = id != null ? id.isPlayerControlled : other.CompareTag("Player");
        if (!ehPlayer) return;

        pisouNaArena = true;
    }

    private void Update()
    {
        if (!tutorialAtivo || tutorialConcluido) return;
        if (GameplayLockManager.Instance != null && GameplayLockManager.Instance.EmCutscene) return;

        if (portaoJaAbriu)
        {
            FinalizarTutorial();
            return;
        }

        if (!pisouNaArena && !EhKataraControlada())
        {
            timerTrocaInicial += Time.deltaTime;
        }

        AtualizarEtapaHUD();
    }

    private void AtualizarEtapaHUD()
    {
        EtapaTutorialKatara proximaEtapa = CalcularEtapaAtual();
        if (proximaEtapa == etapaAtual) return;

        etapaAtual = proximaEtapa;
        AplicarComandosHUD(etapaAtual);
    }

    private EtapaTutorialKatara CalcularEtapaAtual()
    {
        if (portaoJaAbriu)
        {
            return EtapaTutorialKatara.Concluido;
        }

        if (legoBuilderManivela != null && legoBuilderManivela.estaConstruido)
        {
            if (exigirAangParaManivela && !EhAangControlado())
            {
                return EtapaTutorialKatara.TrocarParaAang;
            }

            if (EstaPertoDaManivela())
            {
                return EtapaTutorialKatara.GirarManivela;
            }

            return EtapaTutorialKatara.Oculto;
        }

        if (legoBuilderManivela != null && legoBuilderManivela.gameObject.activeInHierarchy)
        {
            return EtapaTutorialKatara.ConstruirManivela;
        }

        if (ganchoModular != null && !ganchoModular.gameObject.activeInHierarchy)
        {
            return EtapaTutorialKatara.Oculto;
        }

        if (waterHookKatara != null && waterHookKatara.EstaUsandoGancho)
        {
            return EtapaTutorialKatara.PuxarGancho;
        }

        if (waterHookKatara != null && waterHookKatara.EstaMirandoEmGancho)
        {
            return EtapaTutorialKatara.LancarChicote;
        }

        if (waterHookKatara != null && waterHookKatara.EstaSegurandoMira)
        {
            return EtapaTutorialKatara.MirarGancho;
        }

        if (pisouNaArena)
        {
            if (exigirKataraParaEtapasGancho && !EhKataraControlada())
            {
                return EtapaTutorialKatara.TrocarParaKatara;
            }

            return EtapaTutorialKatara.AtivarDobraAgua;
        }

        if (!EhKataraControlada())
        {
            if (tempoExibicaoTrocaInicial <= 0f || timerTrocaInicial <= tempoExibicaoTrocaInicial)
            {
                return EtapaTutorialKatara.TrocarParaKatara;
            }
        }

        return EtapaTutorialKatara.Oculto;
    }

    private void AplicarComandosHUD(EtapaTutorialKatara etapa)
    {
        BarraTutorialHUD hud = BarraTutorialHUD.Instance;
        if (hud == null) return;

        List<PedidoComandoHUD> lista = null;

        switch (etapa)
        {
            case EtapaTutorialKatara.TrocarParaKatara:
                lista = comandosTrocarParaKatara;
                break;
            case EtapaTutorialKatara.AtivarDobraAgua:
                lista = comandosAtivarDobraAgua;
                break;
            case EtapaTutorialKatara.MirarGancho:
                lista = comandosMirarGancho;
                break;
            case EtapaTutorialKatara.LancarChicote:
                lista = comandosLancarChicote;
                break;
            case EtapaTutorialKatara.PuxarGancho:
                lista = comandosPuxarGancho;
                break;
            case EtapaTutorialKatara.ConstruirManivela:
                lista = comandosConstruirManivela;
                break;
            case EtapaTutorialKatara.TrocarParaAang:
                lista = comandosTrocarParaAang;
                break;
            case EtapaTutorialKatara.GirarManivela:
                lista = comandosGirarManivela;
                break;
        }

        if (lista != null && lista.Count > 0)
        {
            hud.MostrarComandos(lista);
        }
        else
        {
            hud.EsconderBarra();
        }
    }

    private bool EhKataraControlada()
    {
        if (identidadeKatara != null)
        {
            return identidadeKatara.isPlayerControlled;
        }

        if (waterHookKatara != null && waterHookKatara.identidade != null)
        {
            return waterHookKatara.identidade.isPlayerControlled;
        }

        return false;
    }

    private bool EhAangControlado()
    {
        if (identidadeAang != null)
        {
            return identidadeAang.isPlayerControlled;
        }

        return !EhKataraControlada();
    }

    private bool EstaPertoDaManivela()
    {
        if (portaoManivela == null) return false;

        IdentidadePersonagem alvo = identidadeAang != null && identidadeAang.isPlayerControlled
            ? identidadeAang
            : (identidadeKatara != null && identidadeKatara.isPlayerControlled ? identidadeKatara : null);

        if (alvo == null) return false;

        Vector3 centro = portaoManivela.transform.position + portaoManivela.offsetCentroInteracao;
        Vector2 centroPlano = new Vector2(centro.x, centro.z);
        Vector2 playerPlano = new Vector2(alvo.transform.position.x, alvo.transform.position.z);

        return Vector2.Distance(playerPlano, centroPlano) <= portaoManivela.raioDeInteracao;
    }

    private void ResolverReferenciasAutomaticas()
    {
        if (identidadeKatara == null && waterHookKatara != null)
        {
            identidadeKatara = waterHookKatara.identidade != null
                ? waterHookKatara.identidade
                : waterHookKatara.GetComponent<IdentidadePersonagem>();
        }

        if (identidadeAang == null)
        {
            IdentidadePersonagem[] todos = FindObjectsByType<IdentidadePersonagem>(FindObjectsSortMode.None);
            for (int i = 0; i < todos.Length; i++)
            {
                if (todos[i] != null && todos[i].idDoPersonagem == PersonagemID.Aang)
                {
                    identidadeAang = todos[i];
                    break;
                }
            }
        }
    }

    private void OnDrawGizmosSelected()
    {
        if (!mostrarGizmos) return;

        Collider col = GetComponent<Collider>();
        if (col != null)
        {
            Gizmos.color = new Color(0.15f, 0.75f, 1f, 0.22f);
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

        if (ganchoModular != null)
        {
            Gizmos.color = Color.blue;
            Gizmos.DrawLine(transform.position, ganchoModular.transform.position);
        }

        if (legoBuilderManivela != null)
        {
            Gizmos.color = Color.yellow;
            Gizmos.DrawLine(transform.position, legoBuilderManivela.transform.position);
        }

        if (portaoManivela != null)
        {
            Gizmos.color = Color.green;
            Gizmos.DrawLine(transform.position, portaoManivela.transform.position);
        }
    }
}