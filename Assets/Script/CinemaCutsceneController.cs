using System.Collections;
using Unity.Cinemachine;
using UnityEngine;

public class CinemaCutsceneController : MonoBehaviour
{
    public static CinemaCutsceneController Instance { get; private set; }

    [Header("Camera Cinematica Unica")]
    [SerializeField] private CinemachineCamera camCinematica;
    [SerializeField] private CinemachineBrain cinemachineBrain;
    [SerializeField] private int prioridadeCameraCutscene = 50;
    [SerializeField] private AnimationCurve curvaViagemCamera = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);

    [Header("Barras Pretas (Letterbox)")]
    [SerializeField] private RectTransform barraSuperior;
    [SerializeField] private RectTransform barraInferior;
    [SerializeField] private float alturaBarras = 115f;
    [SerializeField] private float duracaoAnimacaoBarras = 0.45f;

    [Header("Tela Preta de Fade")]
    [SerializeField] private CanvasGroup telaPreta;
    [SerializeField] private bool iniciarComTelaPreta = true;
    [SerializeField] private float duracaoFadeTelaPadrao = 0.8f;

    [Header("Configuracao de Tempo")]
    [SerializeField] private bool usarTempoNaoEscalado = true;

    [Header("Gizmos e Teste Rapido de Viagem")]
    [SerializeField] private bool mostrarGizmosTrajetoria = true;
    [SerializeField] private Transform[] pontosPreviewTrajetoria;
    [SerializeField] private float duracaoTesteViagem = 2.2f;

    private Coroutine rotinaBarras;
    private Coroutine rotinaTelaPreta;
    private Coroutine rotinaViagemCamera;
    private Coroutine rotinaTeste;
    private CinemachineBlendDefinition blendOriginal;
    private bool temBlendSalvo;
    private bool emModoCutscene;

    public bool EmModoCutscene => emModoCutscene;
    public CinemachineCamera CamCinematica => camCinematica;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        ObterBrain();

        if (camCinematica != null)
        {
            camCinematica.Priority = prioridadeCameraCutscene;
            camCinematica.gameObject.SetActive(false);
        }

        if (telaPreta != null)
        {
            telaPreta.interactable = false;
            telaPreta.blocksRaycasts = false;
            DefinirTelaPretaImediata(iniciarComTelaPreta);
        }

        DefinirBarrasImediatas(false);
    }

    private void OnDisable()
    {
        RestaurarBlendOriginal();
    }

    public void EntrarModoCutscene(bool mostrarBarras = true, bool barrasImediatas = false)
    {
        emModoCutscene = true;

        if (GameplayLockManager.Instance != null)
        {
            GameplayLockManager.Instance.DefinirModoCutscene(true);
        }

        if (BarraTutorialHUD.Instance != null)
        {
            BarraTutorialHUD.Instance.EsconderBarra();
        }

        if (camCinematica != null)
        {
            camCinematica.Priority = prioridadeCameraCutscene;
            camCinematica.gameObject.SetActive(true);
        }

        if (mostrarBarras)
        {
            if (barrasImediatas)
            {
                DefinirBarrasImediatas(true);
            }
            else
            {
                MostrarBarrasCinema();
            }
        }
    }

    public void SairModoCutscene()
    {
        emModoCutscene = false;
        RestaurarBlendOriginal();

        if (rotinaViagemCamera != null)
        {
            StopCoroutine(rotinaViagemCamera);
            rotinaViagemCamera = null;
        }

        if (camCinematica != null)
        {
            camCinematica.gameObject.SetActive(false);
        }

        EsconderBarrasCinema();

        if (GameplayLockManager.Instance != null)
        {
            GameplayLockManager.Instance.DefinirModoCutscene(false);
        }
    }

    public void PosicionarCameraImediato(Transform pontoDestino, Transform alvoOlhar = null)
    {
        if (camCinematica == null || pontoDestino == null) return;

        if (rotinaViagemCamera != null)
        {
            StopCoroutine(rotinaViagemCamera);
            rotinaViagemCamera = null;
        }

        Vector3 pos = pontoDestino.position;
        Quaternion rot = CalcularRotacaoAlvo(pontoDestino, alvoOlhar);

        camCinematica.transform.SetPositionAndRotation(pos, rot);
        camCinematica.ForceCameraPosition(pos, rot);
        camCinematica.PreviousStateIsValid = false;
    }

    public Coroutine GarantirCorteInicialCamera()
    {
        return StartCoroutine(RotinaGarantirCorteInicialCamera());
    }

    private IEnumerator RotinaGarantirCorteInicialCamera()
    {
        CinemachineBrain brain = ObterBrain();
        if (brain == null)
        {
            yield break;
        }

        if (!temBlendSalvo)
        {
            blendOriginal = brain.DefaultBlend;
            temBlendSalvo = true;
        }

        CinemachineBlendDefinition corte = blendOriginal;
        corte.Style = CinemachineBlendDefinition.Styles.Cut;
        corte.Time = 0f;
        brain.DefaultBlend = corte;
        brain.ActiveBlend = null;

        if (camCinematica != null)
        {
            Vector3 pos = camCinematica.transform.position;
            Quaternion rot = camCinematica.transform.rotation;
            camCinematica.ForceCameraPosition(pos, rot);
            camCinematica.PreviousStateIsValid = false;
            brain.transform.SetPositionAndRotation(pos, rot);
        }

        yield return null;
        yield return null;

        brain.ActiveBlend = null;
        RestaurarBlendOriginal();
    }

    private CinemachineBrain ObterBrain()
    {
        if (cinemachineBrain != null) return cinemachineBrain;

        if (Camera.main != null)
        {
            cinemachineBrain = Camera.main.GetComponent<CinemachineBrain>();
        }

        if (cinemachineBrain == null)
        {
            cinemachineBrain = FindFirstObjectByType<CinemachineBrain>();
        }

        return cinemachineBrain;
    }

    private void RestaurarBlendOriginal()
    {
        if (!temBlendSalvo) return;

        CinemachineBrain brain = ObterBrain();
        if (brain != null)
        {
            brain.DefaultBlend = blendOriginal;
        }

        temBlendSalvo = false;
    }

    public Coroutine MoverCameraPara(Transform pontoDestino, Transform alvoOlhar = null, float duracao = 1.8f)
    {
        if (camCinematica == null || pontoDestino == null) return null;

        if (rotinaViagemCamera != null)
        {
            StopCoroutine(rotinaViagemCamera);
        }

        rotinaViagemCamera = StartCoroutine(RotinaMoverCamera(pontoDestino, alvoOlhar, duracao));
        return rotinaViagemCamera;
    }

    public Coroutine FadeTelaPreta(float alphaAlvo, float duracao = -1f)
    {
        if (telaPreta == null) return null;

        float tempoFinal = duracao >= 0f ? duracao : duracaoFadeTelaPadrao;

        if (rotinaTelaPreta != null)
        {
            StopCoroutine(rotinaTelaPreta);
        }

        rotinaTelaPreta = StartCoroutine(RotinaFadeTelaPreta(alphaAlvo, tempoFinal));
        return rotinaTelaPreta;
    }

    public void DefinirTelaPretaImediata(bool escura)
    {
        if (rotinaTelaPreta != null)
        {
            StopCoroutine(rotinaTelaPreta);
            rotinaTelaPreta = null;
        }

        if (telaPreta != null)
        {
            telaPreta.alpha = escura ? 1f : 0f;
        }
    }

    public Coroutine MostrarBarrasCinema()
    {
        return IniciarAnimacaoBarras(alturaBarras);
    }

    public Coroutine EsconderBarrasCinema()
    {
        return IniciarAnimacaoBarras(0f);
    }

    public void DefinirBarrasImediatas(bool visiveis)
    {
        if (rotinaBarras != null)
        {
            StopCoroutine(rotinaBarras);
            rotinaBarras = null;
        }

        AplicarAlturaBarras(visiveis ? alturaBarras : 0f);
    }

    private Coroutine IniciarAnimacaoBarras(float alturaAlvo)
    {
        if (barraSuperior == null && barraInferior == null) return null;

        if (rotinaBarras != null)
        {
            StopCoroutine(rotinaBarras);
        }

        rotinaBarras = StartCoroutine(RotinaAnimarBarras(alturaAlvo, duracaoAnimacaoBarras));
        return rotinaBarras;
    }

    private IEnumerator RotinaAnimarBarras(float alturaAlvo, float duracao)
    {
        float alturaInicial = barraSuperior != null ? barraSuperior.sizeDelta.y : barraInferior.sizeDelta.y;
        float tempo = 0f;

        if (duracao <= 0f)
        {
            AplicarAlturaBarras(alturaAlvo);
            rotinaBarras = null;
            yield break;
        }

        while (tempo < duracao)
        {
            tempo += ObterDeltaTime();
            float t = Mathf.Clamp01(tempo / duracao);
            float suave = Mathf.SmoothStep(0f, 1f, t);
            AplicarAlturaBarras(Mathf.Lerp(alturaInicial, alturaAlvo, suave));
            yield return null;
        }

        AplicarAlturaBarras(alturaAlvo);
        rotinaBarras = null;
    }

    private void AplicarAlturaBarras(float altura)
    {
        if (barraSuperior != null)
        {
            barraSuperior.sizeDelta = new Vector2(barraSuperior.sizeDelta.x, altura);
        }

        if (barraInferior != null)
        {
            barraInferior.sizeDelta = new Vector2(barraInferior.sizeDelta.x, altura);
        }
    }

    private IEnumerator RotinaFadeTelaPreta(float alphaAlvo, float duracao)
    {
        float alphaInicial = telaPreta.alpha;
        float tempo = 0f;

        if (duracao <= 0f)
        {
            telaPreta.alpha = alphaAlvo;
            rotinaTelaPreta = null;
            yield break;
        }

        while (tempo < duracao)
        {
            tempo += ObterDeltaTime();
            float t = Mathf.Clamp01(tempo / duracao);
            float suave = Mathf.SmoothStep(0f, 1f, t);
            telaPreta.alpha = Mathf.Lerp(alphaInicial, alphaAlvo, suave);
            yield return null;
        }

        telaPreta.alpha = alphaAlvo;
        rotinaTelaPreta = null;
    }

    private IEnumerator RotinaMoverCamera(Transform pontoDestino, Transform alvoOlhar, float duracao)
    {
        Vector3 posInicial = camCinematica.transform.position;
        Quaternion rotInicial = camCinematica.transform.rotation;
        Vector3 posFinal = pontoDestino.position;
        Quaternion rotFinal = CalcularRotacaoAlvo(pontoDestino, alvoOlhar);

        if (duracao <= 0f)
        {
            camCinematica.transform.position = posFinal;
            camCinematica.transform.rotation = rotFinal;
            rotinaViagemCamera = null;
            yield break;
        }

        float tempo = 0f;

        while (tempo < duracao)
        {
            tempo += ObterDeltaTime();
            float t = Mathf.Clamp01(tempo / duracao);
            float curva = curvaViagemCamera != null ? curvaViagemCamera.Evaluate(t) : Mathf.SmoothStep(0f, 1f, t);

            camCinematica.transform.position = Vector3.Lerp(posInicial, posFinal, curva);

            Quaternion rotAtualAlvo = alvoOlhar != null
                ? CalcularRotacaoParaAlvo(camCinematica.transform.position, alvoOlhar.position, rotFinal)
                : rotFinal;

            camCinematica.transform.rotation = Quaternion.Slerp(rotInicial, rotAtualAlvo, curva);
            yield return null;
        }

        camCinematica.transform.position = posFinal;
        camCinematica.transform.rotation = alvoOlhar != null
            ? CalcularRotacaoParaAlvo(posFinal, alvoOlhar.position, rotFinal)
            : rotFinal;

        rotinaViagemCamera = null;
    }

    private Quaternion CalcularRotacaoAlvo(Transform pontoDestino, Transform alvoOlhar)
    {
        if (alvoOlhar == null)
        {
            return pontoDestino.rotation;
        }

        return CalcularRotacaoParaAlvo(pontoDestino.position, alvoOlhar.position, pontoDestino.rotation);
    }

    private Quaternion CalcularRotacaoParaAlvo(Vector3 origem, Vector3 destino, Quaternion fallback)
    {
        Vector3 dir = destino - origem;
        if (dir.sqrMagnitude <= 0.0001f)
        {
            return fallback;
        }

        return Quaternion.LookRotation(dir.normalized, Vector3.up);
    }

    private float ObterDeltaTime()
    {
        return usarTempoNaoEscalado ? Time.unscaledDeltaTime : Time.deltaTime;
    }

    [ContextMenu("Testar Cutscene (Pontos de Preview)")]
    private void ContextTestarCutscene()
    {
        if (!Application.isPlaying) return;

        if (rotinaTeste != null)
        {
            StopCoroutine(rotinaTeste);
        }

        rotinaTeste = StartCoroutine(RotinaTesteViagem());
    }

    private IEnumerator RotinaTesteViagem()
    {
        DefinirTelaPretaImediata(true);

        if (pontosPreviewTrajetoria != null && pontosPreviewTrajetoria.Length > 0 && pontosPreviewTrajetoria[0] != null)
        {
            PosicionarCameraImediato(pontosPreviewTrajetoria[0]);
        }

        EntrarModoCutscene(true, true);
        yield return GarantirCorteInicialCamera();
        yield return FadeTelaPreta(0f, duracaoFadeTelaPadrao);
        yield return new WaitForSecondsRealtime(0.8f);

        if (pontosPreviewTrajetoria != null)
        {
            for (int i = 1; i < pontosPreviewTrajetoria.Length; i++)
            {
                if (pontosPreviewTrajetoria[i] == null) continue;
                yield return MoverCameraPara(pontosPreviewTrajetoria[i], null, duracaoTesteViagem);
                yield return new WaitForSecondsRealtime(0.8f);
            }
        }

        SairModoCutscene();
        rotinaTeste = null;
    }

    private void OnDrawGizmos()
    {
        if (!mostrarGizmosTrajetoria || pontosPreviewTrajetoria == null || pontosPreviewTrajetoria.Length == 0)
        {
            return;
        }

        for (int i = 0; i < pontosPreviewTrajetoria.Length; i++)
        {
            Transform ponto = pontosPreviewTrajetoria[i];
            if (ponto == null) continue;

            Gizmos.color = Color.cyan;
            Gizmos.DrawWireSphere(ponto.position, 0.35f);

            Gizmos.color = Color.yellow;
            Gizmos.DrawRay(ponto.position, ponto.forward * 2.2f);

            if (i > 0 && pontosPreviewTrajetoria[i - 1] != null)
            {
                Gizmos.color = new Color(0f, 1f, 0.85f, 0.75f);
                Gizmos.DrawLine(pontosPreviewTrajetoria[i - 1].position, ponto.position);
            }
        }
    }
}