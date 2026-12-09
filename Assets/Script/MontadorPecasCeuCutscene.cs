using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class MontadorPecasCeuCutscene : MonoBehaviour
{
    private struct DadosPeca
    {
        public Transform transform;
        public MeshRenderer renderer;
        public Vector3 posLocalFinal;
        public Quaternion rotLocalFinal;
        public Vector3 escalaLocalFinal;
        public float alturaOrdenacao;
    }

    [Header("Objetos Raiz para Montar (Ex: Portao ou Caixa + Garra)")]
    [SerializeField] private List<Transform> raizesParaMontar = new List<Transform>();
    [SerializeField] private List<Behaviour> componentesParaTravarEnquantoEscondido = new List<Behaviour>();

    [Header("Sincronia e Movimento de Queda")]
    [SerializeField] private bool iniciarEscondido = true;
    [SerializeField] private bool ordenarDeBaixoParaCima = true;
    [SerializeField] private float atrasoInicial = 0f;
    [SerializeField] private float duracaoTotalMontagem = 1.6f;
    [SerializeField] private float duracaoQuedaPorPeca = 0.45f;
    [SerializeField] private float alturaQueda = 12f;
    [SerializeField] private float variacaoAltura = 2.5f;
    [SerializeField] private float dispersaoHorizontal = 0.8f;
    [SerializeField] private float anguloGiroInicial = 140f;
    [SerializeField] private bool escalarAoCair = true;
    [SerializeField] private AnimationCurve curvaQueda = new AnimationCurve(
        new Keyframe(0f, 0f),
        new Keyframe(0.84f, 1.03f),
        new Keyframe(1f, 1f)
    );
    [SerializeField] private bool usarTempoNaoEscalado = true;

    [Header("Audio Opcional")]
    [SerializeField] private AudioSource audioSource;
    [SerializeField] private AudioClip somEncaixePeca;
    [SerializeField] private float intervaloMinimoSom = 0.05f;
    [SerializeField] private float variacaoPitch = 0.12f;

    [Header("Gizmos")]
    [SerializeField] private bool mostrarGizmos = true;

    private readonly List<DadosPeca> pecas = new List<DadosPeca>();
    private readonly List<Collider> colisores = new List<Collider>();
    private Coroutine rotinaMontagem;
    private float ultimoInstanteSom = -10f;
    private bool inicializado;
    private bool jaMontado;

    public bool JaMontado => jaMontado;

    private void Awake()
    {
        Inicializar();

        if (iniciarEscondido)
        {
            EsconderImediato();
        }
        else
        {
            jaMontado = true;
        }
    }

    private void Inicializar()
    {
        if (inicializado) return;

        pecas.Clear();
        colisores.Clear();

        List<Transform> alvos = new List<Transform>();
        if (raizesParaMontar != null && raizesParaMontar.Count > 0)
        {
            alvos.AddRange(raizesParaMontar);
        }
        else
        {
            alvos.Add(transform);
        }

        for (int a = 0; a < alvos.Count; a++)
        {
            Transform raiz = alvos[a];
            if (raiz == null) continue;

            MeshRenderer[] renderers = raiz.GetComponentsInChildren<MeshRenderer>(false);
            for (int i = 0; i < renderers.Length; i++)
            {
                MeshRenderer mr = renderers[i];
                if (mr == null) continue;
                if (mr.GetComponentInParent<LegoBuilder>() != null) continue;

                pecas.Add(new DadosPeca
                {
                    transform = mr.transform,
                    renderer = mr,
                    posLocalFinal = mr.transform.localPosition,
                    rotLocalFinal = mr.transform.localRotation,
                    escalaLocalFinal = mr.transform.localScale,
                    alturaOrdenacao = mr.bounds.min.y
                });
            }

            Collider[] cols = raiz.GetComponentsInChildren<Collider>(false);
            for (int i = 0; i < cols.Length; i++)
            {
                Collider col = cols[i];
                if (col == null) continue;
                if (col.GetComponentInParent<LegoBuilder>() != null) continue;
                if (!colisores.Contains(col)) colisores.Add(col);
            }
        }

        if (ordenarDeBaixoParaCima)
        {
            pecas.Sort((x, y) => x.alturaOrdenacao.CompareTo(y.alturaOrdenacao));
        }

        inicializado = true;
    }

    public void EsconderImediato()
    {
        Inicializar();
        jaMontado = false;

        if (rotinaMontagem != null)
        {
            StopCoroutine(rotinaMontagem);
            rotinaMontagem = null;
        }

        for (int i = 0; i < pecas.Count; i++)
        {
            DadosPeca p = pecas[i];
            if (p.transform != null)
            {
                p.transform.localPosition = p.posLocalFinal;
                p.transform.localRotation = p.rotLocalFinal;
                p.transform.localScale = p.escalaLocalFinal;
            }

            if (p.renderer != null)
            {
                p.renderer.enabled = false;
            }
        }

        DefinirInteracaoAtiva(false);
    }

    public void MostrarMontadoImediato()
    {
        Inicializar();

        if (rotinaMontagem != null)
        {
            StopCoroutine(rotinaMontagem);
            rotinaMontagem = null;
        }

        for (int i = 0; i < pecas.Count; i++)
        {
            DadosPeca p = pecas[i];
            if (p.transform != null)
            {
                p.transform.localPosition = p.posLocalFinal;
                p.transform.localRotation = p.rotLocalFinal;
                p.transform.localScale = p.escalaLocalFinal;
            }

            if (p.renderer != null)
            {
                p.renderer.enabled = true;
            }
        }

        DefinirInteracaoAtiva(true);
        jaMontado = true;
    }

    public Coroutine IniciarMontagem()
    {
        Inicializar();

        if (rotinaMontagem != null)
        {
            StopCoroutine(rotinaMontagem);
        }

        rotinaMontagem = StartCoroutine(RotinaMontagem());
        return rotinaMontagem;
    }

    private IEnumerator RotinaMontagem()
    {
        if (atrasoInicial > 0f)
        {
            yield return EsperarSegundos(atrasoInicial);
        }

        if (pecas.Count == 0)
        {
            DefinirInteracaoAtiva(true);
            jaMontado = true;
            rotinaMontagem = null;
            yield break;
        }

        float quedaReal = Mathf.Clamp(duracaoQuedaPorPeca, 0.05f, Mathf.Max(0.05f, duracaoTotalMontagem));
        float janelaDistribuicao = Mathf.Max(0f, duracaoTotalMontagem - quedaReal);
        float intervalo = pecas.Count > 1 ? janelaDistribuicao / (pecas.Count - 1) : 0f;

        int pendentes = 0;
        float tempoAcumulado = 0f;

        for (int i = 0; i < pecas.Count; i++)
        {
            float alvoDisparo = i * intervalo;
            while (tempoAcumulado < alvoDisparo)
            {
                tempoAcumulado += ObterDeltaTime();
                yield return null;
            }

            DadosPeca peca = pecas[i];
            if (peca.transform == null) continue;

            pendentes++;
            StartCoroutine(RotinaCairPeca(peca, quedaReal, () => pendentes--));
        }

        while (pendentes > 0)
        {
            yield return null;
        }

        DefinirInteracaoAtiva(true);
        jaMontado = true;
        rotinaMontagem = null;
    }

    private IEnumerator RotinaCairPeca(DadosPeca peca, float duracaoQueda, System.Action aoFinalizar)
    {
        Transform pai = peca.transform.parent;

        Vector3 offsetMundo = new Vector3(
            Random.Range(-dispersaoHorizontal, dispersaoHorizontal),
            alturaQueda + Random.Range(0f, variacaoAltura),
            Random.Range(-dispersaoHorizontal, dispersaoHorizontal)
        );

        Vector3 posMundoFinal = pai != null ? pai.TransformPoint(peca.posLocalFinal) : peca.posLocalFinal;
        Vector3 posLocalInicial = pai != null ? pai.InverseTransformPoint(posMundoFinal + offsetMundo) : (peca.posLocalFinal + offsetMundo);

        Quaternion giroAleatorio = Quaternion.Euler(
            Random.Range(-anguloGiroInicial, anguloGiroInicial),
            Random.Range(-anguloGiroInicial, anguloGiroInicial),
            Random.Range(-anguloGiroInicial, anguloGiroInicial)
        );
        Quaternion rotLocalInicial = peca.rotLocalFinal * giroAleatorio;

        peca.transform.localPosition = posLocalInicial;
        peca.transform.localRotation = rotLocalInicial;
        peca.transform.localScale = escalarAoCair ? Vector3.zero : peca.escalaLocalFinal;

        if (peca.renderer != null)
        {
            peca.renderer.enabled = true;
        }

        float tempo = 0f;
        while (tempo < duracaoQueda)
        {
            tempo += ObterDeltaTime();
            float t = Mathf.Clamp01(tempo / duracaoQueda);
            float valorCurva = curvaQueda != null ? curvaQueda.Evaluate(t) : Mathf.SmoothStep(0f, 1f, t);

            peca.transform.localPosition = Vector3.LerpUnclamped(posLocalInicial, peca.posLocalFinal, valorCurva);
            peca.transform.localRotation = Quaternion.Slerp(rotLocalInicial, peca.rotLocalFinal, Mathf.SmoothStep(0f, 1f, t));

            if (escalarAoCair)
            {
                float tEscala = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t * 3.5f));
                peca.transform.localScale = Vector3.Lerp(Vector3.zero, peca.escalaLocalFinal, tEscala);
            }

            yield return null;
        }

        peca.transform.localPosition = peca.posLocalFinal;
        peca.transform.localRotation = peca.rotLocalFinal;
        peca.transform.localScale = peca.escalaLocalFinal;

        TocarSomEncaixe();
        aoFinalizar?.Invoke();
    }

    private void DefinirInteracaoAtiva(bool ativo)
    {
        for (int i = 0; i < colisores.Count; i++)
        {
            if (colisores[i] != null)
            {
                colisores[i].enabled = ativo;
            }
        }

        if (componentesParaTravarEnquantoEscondido != null)
        {
            for (int i = 0; i < componentesParaTravarEnquantoEscondido.Count; i++)
            {
                if (componentesParaTravarEnquantoEscondido[i] != null)
                {
                    componentesParaTravarEnquantoEscondido[i].enabled = ativo;
                }
            }
        }
    }

    private void TocarSomEncaixe()
    {
        if (audioSource == null || somEncaixePeca == null) return;

        float agora = usarTempoNaoEscalado ? Time.unscaledTime : Time.time;
        if (agora - ultimoInstanteSom < intervaloMinimoSom) return;

        ultimoInstanteSom = agora;
        audioSource.pitch = 1f + Random.Range(-variacaoPitch, variacaoPitch);
        audioSource.PlayOneShot(somEncaixePeca);
    }

    private IEnumerator EsperarSegundos(float segundos)
    {
        float tempo = 0f;
        while (tempo < segundos)
        {
            tempo += ObterDeltaTime();
            yield return null;
        }
    }

    private float ObterDeltaTime()
    {
        return usarTempoNaoEscalado ? Time.unscaledDeltaTime : Time.deltaTime;
    }

    [ContextMenu("Testar Montagem Agora")]
    private void ContextTestarMontagem()
    {
        if (!Application.isPlaying) return;
        EsconderImediato();
        IniciarMontagem();
    }

    [ContextMenu("Esconder Agora")]
    private void ContextEsconder()
    {
        if (!Application.isPlaying) return;
        EsconderImediato();
    }

    private void OnDrawGizmosSelected()
    {
        if (!mostrarGizmos) return;

        List<Transform> alvos = raizesParaMontar != null && raizesParaMontar.Count > 0
            ? raizesParaMontar
            : new List<Transform> { transform };

        for (int a = 0; a < alvos.Count; a++)
        {
            if (alvos[a] == null) continue;

            MeshRenderer[] mrs = alvos[a].GetComponentsInChildren<MeshRenderer>(false);
            if (mrs.Length == 0) continue;

            Bounds total = mrs[0].bounds;
            for (int i = 1; i < mrs.Length; i++)
            {
                if (mrs[i].GetComponentInParent<LegoBuilder>() != null) continue;
                total.Encapsulate(mrs[i].bounds);
            }

            Vector3 topoQueda = total.center + Vector3.up * alturaQueda;

            Gizmos.color = Color.cyan;
            Gizmos.DrawWireCube(total.center, total.size);

            Gizmos.color = new Color(1f, 0.8f, 0.15f, 0.75f);
            Gizmos.DrawLine(topoQueda, total.center);
            Gizmos.DrawWireCube(topoQueda, new Vector3(total.size.x, 0.25f, total.size.z));
        }
    }
}