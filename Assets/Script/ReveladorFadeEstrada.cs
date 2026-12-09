using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class ReveladorFadeEstrada : MonoBehaviour
{
    private static readonly int IdOpacidadeTrecho = Shader.PropertyToID("_OpacidadeTrecho");

    [Header("Alvos do Trecho")]
    [SerializeField] private bool pegarFilhosAutomaticamente = true;
    [SerializeField] private List<Transform> objetosDoTrecho = new List<Transform>();

    [Header("Configuracao de Fade")]
    [SerializeField] private bool iniciarEscondido = true;
    [SerializeField] private bool desativarColisoresEnquantoEscondido = true;
    [SerializeField] private float atrasoInicial = 0f;
    [SerializeField] private float duracaoFadeIn = 1.4f;
    [SerializeField, Range(0f, 1f)] private float limiarAtivarColisores = 0.25f;
    [SerializeField] private bool usarTempoNaoEscalado = true;

    [Header("Audio Opcional")]
    [SerializeField] private AudioSource audioSource;
    [SerializeField] private AudioClip somMaterializar;

    [Header("Gizmos")]
    [SerializeField] private bool mostrarGizmos = true;

    private readonly List<MeshRenderer> renderers = new List<MeshRenderer>();
    private readonly List<Collider> colisores = new List<Collider>();
    private MaterialPropertyBlock propBlock;
    private Coroutine rotinaFade;
    private bool inicializado;
    private bool jaRevelado;

    public bool JaRevelado => jaRevelado;

    private void Awake()
    {
        Inicializar();

        if (iniciarEscondido)
        {
            EsconderImediato();
        }
        else
        {
            RevelarImediato();
        }
    }

    private void Inicializar()
    {
        if (inicializado) return;

        propBlock = new MaterialPropertyBlock();
        renderers.Clear();
        colisores.Clear();

        List<Transform> raizes = new List<Transform>();
        if (pegarFilhosAutomaticamente)
        {
            raizes.Add(transform);
        }
        else if (objetosDoTrecho != null)
        {
            raizes.AddRange(objetosDoTrecho);
        }

        for (int r = 0; r < raizes.Count; r++)
        {
            Transform raiz = raizes[r];
            if (raiz == null) continue;

            MeshRenderer[] mrs = raiz.GetComponentsInChildren<MeshRenderer>(true);
            for (int i = 0; i < mrs.Length; i++)
            {
                MeshRenderer mr = mrs[i];
                if (mr == null || mr.gameObject.name.EndsWith("_PrepassProfundidade")) continue;
                if (!renderers.Contains(mr)) renderers.Add(mr);
            }

            Collider[] cols = raiz.GetComponentsInChildren<Collider>(true);
            for (int i = 0; i < cols.Length; i++)
            {
                Collider col = cols[i];
                if (col == null) continue;
                if (!colisores.Contains(col)) colisores.Add(col);
            }
        }

        inicializado = true;
    }

    public void EsconderImediato()
    {
        Inicializar();
        jaRevelado = false;

        if (rotinaFade != null)
        {
            StopCoroutine(rotinaFade);
            rotinaFade = null;
        }

        AplicarOpacidade(0f);
        DefinirRenderersAtivos(false);

        if (desativarColisoresEnquantoEscondido)
        {
            DefinirColisoresAtivos(false);
        }
    }

    public void RevelarImediato()
    {
        Inicializar();
        jaRevelado = true;

        if (rotinaFade != null)
        {
            StopCoroutine(rotinaFade);
            rotinaFade = null;
        }

        DefinirRenderersAtivos(true);
        AplicarOpacidade(1f);
        DefinirColisoresAtivos(true);
    }

    public Coroutine IniciarFadeIn()
    {
        Inicializar();

        if (rotinaFade != null)
        {
            StopCoroutine(rotinaFade);
        }

        rotinaFade = StartCoroutine(RotinaFadeIn());
        return rotinaFade;
    }

    private IEnumerator RotinaFadeIn()
    {
        if (atrasoInicial > 0f)
        {
            yield return EsperarSegundos(atrasoInicial);
        }

        if (audioSource != null && somMaterializar != null)
        {
            audioSource.PlayOneShot(somMaterializar);
        }

        AplicarOpacidade(0f);
        DefinirRenderersAtivos(true);

        bool colisoresAtivados = !desativarColisoresEnquantoEscondido;
        if (colisoresAtivados)
        {
            DefinirColisoresAtivos(true);
        }

        float tempo = 0f;
        float duracao = Mathf.Max(0.01f, duracaoFadeIn);

        while (tempo < duracao)
        {
            tempo += ObterDeltaTime();
            float t = Mathf.Clamp01(tempo / duracao);
            float suave = Mathf.SmoothStep(0f, 1f, t);

            AplicarOpacidade(suave);

            if (!colisoresAtivados && suave >= limiarAtivarColisores)
            {
                DefinirColisoresAtivos(true);
                colisoresAtivados = true;
            }

            yield return null;
        }

        AplicarOpacidade(1f);
        DefinirColisoresAtivos(true);
        jaRevelado = true;
        rotinaFade = null;
    }

    private void AplicarOpacidade(float valor)
    {
        for (int i = 0; i < renderers.Count; i++)
        {
            MeshRenderer mr = renderers[i];
            if (mr == null) continue;

            mr.GetPropertyBlock(propBlock);
            propBlock.SetFloat(IdOpacidadeTrecho, valor);
            mr.SetPropertyBlock(propBlock);
        }
    }

    private void DefinirRenderersAtivos(bool ativo)
    {
        for (int i = 0; i < renderers.Count; i++)
        {
            if (renderers[i] != null)
            {
                renderers[i].enabled = ativo;
            }
        }
    }

    private void DefinirColisoresAtivos(bool ativo)
    {
        for (int i = 0; i < colisores.Count; i++)
        {
            if (colisores[i] != null)
            {
                colisores[i].enabled = ativo;
            }
        }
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

    [ContextMenu("Testar Fade In Agora")]
    private void ContextTestarFadeIn()
    {
        if (!Application.isPlaying) return;
        EsconderImediato();
        IniciarFadeIn();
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

        Gizmos.color = new Color(0.55f, 0.35f, 1f, 0.55f);

        MeshRenderer[] preview = pegarFilhosAutomaticamente
            ? GetComponentsInChildren<MeshRenderer>(true)
            : ColetarPreviewManual();

        for (int i = 0; i < preview.Length; i++)
        {
            if (preview[i] == null || preview[i].gameObject.name.EndsWith("_PrepassProfundidade")) continue;
            Bounds b = preview[i].bounds;
            Gizmos.DrawWireCube(b.center, b.size);
        }
    }

    private MeshRenderer[] ColetarPreviewManual()
    {
        List<MeshRenderer> lista = new List<MeshRenderer>();
        if (objetosDoTrecho == null) return lista.ToArray();

        for (int i = 0; i < objetosDoTrecho.Count; i++)
        {
            if (objetosDoTrecho[i] == null) continue;
            lista.AddRange(objetosDoTrecho[i].GetComponentsInChildren<MeshRenderer>(true));
        }

        return lista.ToArray();
    }
}