using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class CutsceneInicialEstradaAvatar : MonoBehaviour
{
    [Header("Execucao")]
    [SerializeField] private bool executarAoIniciar = true;
    [SerializeField] private bool usarTempoNaoEscalado = true;

    [Header("Tempos da Cutscene")]
    [SerializeField] private float duracaoFadeAberturaTela = 1.0f;
    [SerializeField] private float pausaAposAbrirTela = 0.6f;
    [SerializeField] private float pausaAntesDoRokuSurgir = 0.35f;
    [SerializeField] private float atrasoSustoAoVerRoku = 0.25f;
    [SerializeField] private float duracaoMovimentoParaRokuIntro = 0.9f;
    [SerializeField] private float duracaoViagemParaProximoCilindro = 2.4f;
    [SerializeField] private float pausaAposChegarNoCilindro = 0.25f;
    [SerializeField] private float pausaAntesDeDevolverControle = 0.3f;

    [Header("Pontos da Camera Cinematica")]
    [SerializeField] private Transform pontoCameraInicial;
    [SerializeField] private Transform alvoOlharInicial;
    [SerializeField] private Transform pontoCameraRokuIntro;
    [SerializeField] private Transform alvoOlharRokuIntro;
    [SerializeField] private Transform pontoCameraProximoCilindro;
    [SerializeField] private Transform alvoOlharProximoCilindro;

    [Header("Obstaculos Subindo Durante a Viagem")]
    [SerializeField] private ElevadorObstaculosCutscene obstaculosProximoCilindro;
    [SerializeField] private bool esperarObstaculosTerminaremAntesDoRoku = false;

    [Header("Pontos do Avatar Roku")]
    [SerializeField] private Transform pontoRokuIntro;
    [SerializeField] private Transform alvoOlharRokuNaIntro;
    [SerializeField] private Transform pontoRokuProximoCilindro;
    [SerializeField] private Transform alvoOlharRokuNoCilindro;
    [SerializeField] private bool manterRokuNoProximoCilindro = true;

    [Header("Animacoes de Momentos Chave (Nome do Estado no Animator Base)")]
    [SerializeField] private string estadoAangInicio;
    [SerializeField] private string estadoKataraInicio;
    [SerializeField] private string estadoAangAoVerRoku;
    [SerializeField] private string estadoKataraAoVerRoku;
    [SerializeField] private string estadoRokuIntro;
    [SerializeField] private string estadoRokuProximoCilindro;

    [Header("Dialogos da Cutscene")]
    [SerializeField] private List<FalaDialogo> falasIniciaisAangKatara = new List<FalaDialogo>
    {
        new FalaDialogo { quemFala = PersonagemDialogo.Katara, texto = "Aang... onde estamos? O que e esse lugar?" },
        new FalaDialogo { quemFala = PersonagemDialogo.Aang, texto = "Parece o Mundo Espiritual... mas eu nao sei como voce veio parar aqui comigo!" }
    };

    [SerializeField] private List<FalaDialogo> falasRokuIntro = new List<FalaDialogo>
    {
        new FalaDialogo { quemFala = PersonagemDialogo.Roku, texto = "Acalmem-se. A Estrada do Avatar trouxe voces dois juntos por um motivo." },
        new FalaDialogo { quemFala = PersonagemDialogo.Roku, texto = "Antes de seguirem adiante, precisarao recuperar o controle de seus movimentos e habilidades." }
    };

    [SerializeField] private List<FalaDialogo> falasRokuProximoCilindro = new List<FalaDialogo>
    {
        new FalaDialogo { quemFala = PersonagemDialogo.Roku, texto = "Venham ate mim no proximo altar. Testem seus passos pela estrada." }
    };

    [Header("Liberacao e HUD ao Final da Cutscene")]
    [SerializeField] private bool travarTodasMecanicasAntesDeLiberar = true;
    [SerializeField] private List<MecanicaJogo> mecanicasLiberadasAposIntro = new List<MecanicaJogo>
    {
        MecanicaJogo.Movimento
    };
    [SerializeField] private List<PedidoComandoHUD> comandosHUDAposIntro = new List<PedidoComandoHUD>
    {
        new PedidoComandoHUD { acao = AcaoTutorialHUD.Mover, textoOpcional = "" }
    };

    [Header("Gizmos")]
    [SerializeField] private bool mostrarGizmos = true;

    private Coroutine rotinaCutscene;
    private bool cutsceneConcluida;

    public bool CutsceneConcluida => cutsceneConcluida;

    private void Start()
    {
        if (executarAoIniciar)
        {
            IniciarCutscene();
        }
    }

    public void IniciarCutscene()
    {
        if (rotinaCutscene != null)
        {
            StopCoroutine(rotinaCutscene);
        }

        rotinaCutscene = StartCoroutine(RotinaCutsceneInicial());
    }

    private IEnumerator RotinaCutsceneInicial()
    {
        cutsceneConcluida = false;

        CinemaCutsceneController cinema = CinemaCutsceneController.Instance;
        RokuEspiritualController roku = RokuEspiritualController.Instance;
        DialogoCutsceneController dialogo = DialogoCutsceneController.Instance;
        GameplayLockManager locks = GameplayLockManager.Instance;
        BarraTutorialHUD hud = BarraTutorialHUD.Instance;

        if (hud != null)
        {
            hud.DefinirVisibilidadeImediata(false);
        }

        if (roku != null)
        {
            roku.DefinirOpacidadeImediata(0f);
        }

        if (cinema != null)
        {
            cinema.DefinirTelaPretaImediata(true);

            if (pontoCameraInicial != null)
            {
                cinema.PosicionarCameraImediato(pontoCameraInicial, alvoOlharInicial);
            }

            cinema.EntrarModoCutscene(true, true);
            yield return cinema.GarantirCorteInicialCamera();
            yield return cinema.FadeTelaPreta(0f, duracaoFadeAberturaTela);
        }
        else if (locks != null)
        {
            locks.DefinirModoCutscene(true);
        }

        if (dialogo != null)
        {
            dialogo.TocarAnimacaoTodos(estadoAangInicio, estadoKataraInicio, null);
        }

        if (pausaAposAbrirTela > 0f)
        {
            yield return EsperarSegundos(pausaAposAbrirTela);
        }

        if (dialogo != null && falasIniciaisAangKatara != null && falasIniciaisAangKatara.Count > 0)
        {
            yield return dialogo.ReproduzirDialogo(falasIniciaisAangKatara);
        }

        if (pausaAntesDoRokuSurgir > 0f)
        {
            yield return EsperarSegundos(pausaAntesDoRokuSurgir);
        }

        if (cinema != null && pontoCameraRokuIntro != null)
        {
            yield return cinema.MoverCameraPara(pontoCameraRokuIntro, alvoOlharRokuIntro, duracaoMovimentoParaRokuIntro);
        }

        if (roku != null && pontoRokuIntro != null)
        {
            Coroutine fadeRokuIntro = roku.AparecerEm(pontoRokuIntro, alvoOlharRokuNaIntro);

            if (dialogo != null)
            {
                dialogo.TocarAnimacaoRoku(estadoRokuIntro);
            }

            if (atrasoSustoAoVerRoku > 0f)
            {
                yield return EsperarSegundos(atrasoSustoAoVerRoku);
            }

            if (dialogo != null)
            {
                dialogo.TocarAnimacaoTodos(estadoAangAoVerRoku, estadoKataraAoVerRoku, null);
            }

            yield return fadeRokuIntro;
        }

        if (dialogo != null && falasRokuIntro != null && falasRokuIntro.Count > 0)
        {
            yield return dialogo.ReproduzirDialogo(falasRokuIntro);
        }

        if (roku != null && roku.EstaVisivel)
        {
            yield return roku.Desaparecer();
        }

        Coroutine rotinaObstaculos = null;
        if (obstaculosProximoCilindro != null)
        {
            rotinaObstaculos = obstaculosProximoCilindro.IniciarSubida();
        }

        if (cinema != null && pontoCameraProximoCilindro != null)
        {
            yield return cinema.MoverCameraPara(pontoCameraProximoCilindro, alvoOlharProximoCilindro, duracaoViagemParaProximoCilindro);
        }

        if (esperarObstaculosTerminaremAntesDoRoku && rotinaObstaculos != null)
        {
            yield return rotinaObstaculos;
        }

        if (pausaAposChegarNoCilindro > 0f)
        {
            yield return EsperarSegundos(pausaAposChegarNoCilindro);
        }

        if (roku != null && pontoRokuProximoCilindro != null)
        {
            Coroutine fadeRokuCilindro = roku.AparecerEm(pontoRokuProximoCilindro, alvoOlharRokuNoCilindro);

            if (dialogo != null)
            {
                dialogo.TocarAnimacaoRoku(estadoRokuProximoCilindro);
            }

            yield return fadeRokuCilindro;
        }

        if (dialogo != null && falasRokuProximoCilindro != null && falasRokuProximoCilindro.Count > 0)
        {
            yield return dialogo.ReproduzirDialogo(falasRokuProximoCilindro);
        }

        if (!manterRokuNoProximoCilindro && roku != null && roku.EstaVisivel)
        {
            yield return roku.Desaparecer();
        }

        if (pausaAntesDeDevolverControle > 0f)
        {
            yield return EsperarSegundos(pausaAntesDeDevolverControle);
        }

        if (dialogo != null)
        {
            dialogo.RestaurarTodasAnimacoesParaIdle();
        }

        if (locks != null)
        {
            if (travarTodasMecanicasAntesDeLiberar)
            {
                locks.TravarTudo();
            }

            if (mecanicasLiberadasAposIntro != null)
            {
                for (int i = 0; i < mecanicasLiberadasAposIntro.Count; i++)
                {
                    locks.LiberarMecanica(mecanicasLiberadasAposIntro[i]);
                }
            }
        }

        if (cinema != null)
        {
            cinema.SairModoCutscene();
        }
        else if (locks != null)
        {
            locks.DefinirModoCutscene(false);
        }

        if (hud != null && comandosHUDAposIntro != null && comandosHUDAposIntro.Count > 0)
        {
            hud.MostrarComandos(comandosHUDAposIntro);
        }

        cutsceneConcluida = true;
        rotinaCutscene = null;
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

    [ContextMenu("Testar Cutscene Inicial Agora")]
    private void ContextTestarCutscene()
    {
        if (!Application.isPlaying) return;
        IniciarCutscene();
    }

    private void OnDrawGizmosSelected()
    {
        if (!mostrarGizmos) return;

        Transform ultimoPontoCam = null;

        if (pontoCameraInicial != null)
        {
            DesenharPontoCamera(pontoCameraInicial, Color.cyan);
            ultimoPontoCam = pontoCameraInicial;
        }

        if (pontoCameraRokuIntro != null)
        {
            DesenharPontoCamera(pontoCameraRokuIntro, Color.cyan);
            if (ultimoPontoCam != null)
            {
                Gizmos.color = new Color(0f, 1f, 0.85f, 0.85f);
                Gizmos.DrawLine(ultimoPontoCam.position, pontoCameraRokuIntro.position);
            }
            ultimoPontoCam = pontoCameraRokuIntro;
        }

        if (pontoCameraProximoCilindro != null)
        {
            DesenharPontoCamera(pontoCameraProximoCilindro, Color.cyan);
            if (ultimoPontoCam != null)
            {
                Gizmos.color = new Color(0f, 1f, 0.85f, 0.85f);
                Gizmos.DrawLine(ultimoPontoCam.position, pontoCameraProximoCilindro.position);
            }
        }

        if (pontoRokuIntro != null && pontoRokuProximoCilindro != null)
        {
            Gizmos.color = new Color(1f, 0.35f, 0.9f, 0.7f);
            Gizmos.DrawLine(pontoRokuIntro.position + Vector3.up, pontoRokuProximoCilindro.position + Vector3.up);
        }
    }

    private void DesenharPontoCamera(Transform ponto, Color cor)
    {
        Gizmos.color = cor;
        Gizmos.DrawWireSphere(ponto.position, 0.35f);
        Gizmos.color = Color.yellow;
        Gizmos.DrawRay(ponto.position, ponto.forward * 2f);
    }
}