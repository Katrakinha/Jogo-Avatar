using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class ElevadorObstaculosCutscene : MonoBehaviour
{
    [Header("Obstaculos (Ordem da Cascata)")]
    [SerializeField] private bool pegarFilhosAutomaticamente = true;
    [SerializeField] private List<Transform> obstaculos = new List<Transform>();

    [Header("Movimento de Subida")]
    [SerializeField] private bool iniciarEscondidosAbaixo = true;
    [SerializeField] private bool desativarEnquantoEscondidos = true;
    [SerializeField] private bool escalarAoSubir = true;
    [SerializeField] private float profundidadeInicial = 8f;
    [SerializeField] private float atrasoInicial = 0.25f;
    [SerializeField] private float atrasoEntreObstaculos = 0.18f;
    [SerializeField] private float duracaoSubidaPorObjeto = 0.75f;
    [SerializeField] private AnimationCurve curvaSubida = new AnimationCurve(
        new Keyframe(0f, 0f),
        new Keyframe(0.82f, 1.04f),
        new Keyframe(1f, 1f)
    );
    [SerializeField] private bool usarTempoNaoEscalado = true;

    [Header("Audio Opcional")]
    [SerializeField] private AudioSource audioSource;
    [SerializeField] private AudioClip somSubida;
    [SerializeField] private AudioClip somEncaixe;
    [SerializeField] private float variacaoPitch = 0.08f;

    [Header("Gizmos")]
    [SerializeField] private bool mostrarGizmos = true;

    private readonly List<Vector3> posicoesFinais = new List<Vector3>();
    private readonly List<Vector3> escalasFinais = new List<Vector3>();
    private Coroutine rotinaSequencia;
    private bool dadosInicializados;
    private bool jaSubiram;

    public bool JaSubiram => jaSubiram;

    private void Awake()
    {
        InicializarDados();

        if (iniciarEscondidosAbaixo)
        {
            EsconderAbaixoImediato();
        }
    }

    private void InicializarDados()
    {
        if (dadosInicializados) return;

        if (pegarFilhosAutomaticamente)
        {
            obstaculos.Clear();
            for (int i = 0; i < transform.childCount; i++)
            {
                obstaculos.Add(transform.GetChild(i));
            }
        }

        posicoesFinais.Clear();
        escalasFinais.Clear();

        for (int i = 0; i < obstaculos.Count; i++)
        {
            if (obstaculos[i] != null)
            {
                posicoesFinais.Add(obstaculos[i].position);
                escalasFinais.Add(obstaculos[i].localScale);
            }
            else
            {
                posicoesFinais.Add(Vector3.zero);
                escalasFinais.Add(Vector3.one);
            }
        }

        dadosInicializados = true;
    }

    public void EsconderAbaixoImediato()
    {
        InicializarDados();
        jaSubiram = false;

        for (int i = 0; i < obstaculos.Count; i++)
        {
            Transform item = obstaculos[i];
            if (item == null) continue;

            item.position = posicoesFinais[i] + Vector3.down * profundidadeInicial;

            if (escalarAoSubir)
            {
                item.localScale = Vector3.zero;
            }

            if (desativarEnquantoEscondidos)
            {
                item.gameObject.SetActive(false);
            }
        }
    }

    public void PosicionarNaPosicaoFinalImediato()
    {
        InicializarDados();

        if (rotinaSequencia != null)
        {
            StopCoroutine(rotinaSequencia);
            rotinaSequencia = null;
        }

        for (int i = 0; i < obstaculos.Count; i++)
        {
            Transform item = obstaculos[i];
            if (item == null) continue;

            item.gameObject.SetActive(true);
            item.position = posicoesFinais[i];
            item.localScale = escalasFinais[i];
        }

        jaSubiram = true;
    }

    public Coroutine IniciarSubida()
    {
        InicializarDados();

        if (rotinaSequencia != null)
        {
            StopCoroutine(rotinaSequencia);
        }

        rotinaSequencia = StartCoroutine(RotinaSubirEmCascata());
        return rotinaSequencia;
    }

    private IEnumerator RotinaSubirEmCascata()
    {
        if (atrasoInicial > 0f)
        {
            yield return EsperarSegundos(atrasoInicial);
        }

        int pendentes = 0;

        for (int i = 0; i < obstaculos.Count; i++)
        {
            Transform item = obstaculos[i];
            if (item == null) continue;

            pendentes++;
            StartCoroutine(RotinaSubirItem(item, posicoesFinais[i], escalasFinais[i], () => pendentes--));

            if (atrasoEntreObstaculos > 0f && i < obstaculos.Count - 1)
            {
                yield return EsperarSegundos(atrasoEntreObstaculos);
            }
        }

        while (pendentes > 0)
        {
            yield return null;
        }

        jaSubiram = true;
        rotinaSequencia = null;
    }

    private IEnumerator RotinaSubirItem(Transform item, Vector3 posFinal, Vector3 escalaFinal, System.Action aoFinalizar)
    {
        Vector3 posInicial = posFinal + Vector3.down * profundidadeInicial;

        item.position = posInicial;
        item.localScale = escalarAoSubir ? Vector3.zero : escalaFinal;
        item.gameObject.SetActive(true);

        TocarSom(somSubida);

        if (duracaoSubidaPorObjeto <= 0f)
        {
            item.position = posFinal;
            item.localScale = escalaFinal;
            TocarSom(somEncaixe);
            aoFinalizar?.Invoke();
            yield break;
        }

        float tempo = 0f;

        while (tempo < duracaoSubidaPorObjeto)
        {
            tempo += ObterDeltaTime();
            float t = Mathf.Clamp01(tempo / duracaoSubidaPorObjeto);
            float valorCurva = curvaSubida != null ? curvaSubida.Evaluate(t) : Mathf.SmoothStep(0f, 1f, t);

            item.position = Vector3.LerpUnclamped(posInicial, posFinal, valorCurva);

            if (escalarAoSubir)
            {
                float tEscala = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t * 2.5f));
                item.localScale = Vector3.Lerp(Vector3.zero, escalaFinal, tEscala);
            }

            yield return null;
        }

        item.position = posFinal;
        item.localScale = escalaFinal;
        TocarSom(somEncaixe);
        aoFinalizar?.Invoke();
    }

    private void TocarSom(AudioClip clip)
    {
        if (audioSource == null || clip == null) return;

        audioSource.pitch = 1f + Random.Range(-variacaoPitch, variacaoPitch);
        audioSource.PlayOneShot(clip);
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

    [ContextMenu("Testar Subida Agora")]
    private void ContextTestarSubida()
    {
        if (!Application.isPlaying) return;
        EsconderAbaixoImediato();
        IniciarSubida();
    }

    private void OnDrawGizmosSelected()
    {
        if (!mostrarGizmos) return;

        List<Transform> listaPreview = new List<Transform>();
        if (pegarFilhosAutomaticamente)
        {
            for (int i = 0; i < transform.childCount; i++)
            {
                listaPreview.Add(transform.GetChild(i));
            }
        }
        else if (obstaculos != null)
        {
            listaPreview.AddRange(obstaculos);
        }

        Vector3? ultimaPosFinal = null;

        for (int i = 0; i < listaPreview.Count; i++)
        {
            Transform item = listaPreview[i];
            if (item == null) continue;

            Vector3 posFinal = Application.isPlaying && i < posicoesFinais.Count
                ? posicoesFinais[i]
                : item.position;
            Vector3 posInicio = posFinal + Vector3.down * profundidadeInicial;

            Gizmos.color = new Color(1f, 0.55f, 0.1f, 0.85f);
            Gizmos.DrawWireSphere(posInicio, 0.25f);
            Gizmos.DrawLine(posInicio, posFinal);

            Gizmos.color = Color.cyan;
            Gizmos.DrawWireSphere(posFinal, 0.3f);

            if (ultimaPosFinal.HasValue)
            {
                Gizmos.color = new Color(0.2f, 1f, 0.45f, 0.85f);
                Gizmos.DrawLine(ultimaPosFinal.Value, posFinal);
            }

            ultimaPosFinal = posFinal;
        }
    }
}