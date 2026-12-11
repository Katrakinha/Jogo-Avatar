using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

public class Nuvens3DMenu : MonoBehaviour
{
    private class InstanciaNuvem
    {
        public Transform raiz;
        public List<Transform> gomos = new List<Transform>();
        public Vector3 escalaAlvo;
        public float velocidade;
        public float yBase;
        public float faseBalanco;
        public float posXLocal;
        public float posZLocal;
    }

    [Header("Visual (Reaproveita Material Existente)")]
    [SerializeField] private Material materialNuvem;
    [SerializeField] private Mesh malhaBaseOpcional;

    [Header("Geracao Procedural de Cada Nuvem")]
    [SerializeField, Min(1)] private int quantidadeNuvens = 14;
    [SerializeField, Range(1, 8)] private int gomosMinimo = 3;
    [SerializeField, Range(1, 10)] private int gomosMaximo = 6;
    [SerializeField] private Vector3 espalhamentoGomos = new Vector3(2.2f, 0.65f, 1.3f);
    [SerializeField] private Vector3 escalaMinimaGomo = new Vector3(1.1f, 0.75f, 1.0f);
    [SerializeField] private Vector3 escalaMaximaGomo = new Vector3(2.2f, 1.35f, 1.9f);
    [SerializeField] private bool reformatarAoReciclar = true;

    [Header("Area de Distribuicao e Vento")]
    [SerializeField] private Vector3 tamanhoArea = new Vector3(130f, 18f, 45f);
    [SerializeField] private bool moverParaDireita = true;
    [SerializeField, Min(0.1f)] private float velocidadeMinima = 0.6f;
    [SerializeField, Min(0.1f)] private float velocidadeMaxima = 1.8f;
    [SerializeField, Range(0.05f, 0.45f)] private float margemFadeBorda = 0.16f;

    [Header("Variacao Geral e Flutuacao")]
    [SerializeField] private Vector3 escalaMinimaNuvem = new Vector3(2.0f, 1.2f, 1.8f);
    [SerializeField] private Vector3 escalaMaximaNuvem = new Vector3(4.5f, 2.2f, 3.6f);
    [SerializeField] private bool rotacaoAleatoriaY = true;
    [SerializeField] private float amplitudeFlutuacao = 0.35f;
    [SerializeField] private float velocidadeFlutuacao = 0.55f;

    [Header("Gizmos")]
    [SerializeField] private bool mostrarGizmos = true;
    [SerializeField] private bool mostrarGizmosSempre = true;

    private readonly List<InstanciaNuvem> nuvensAtivas = new List<InstanciaNuvem>();
    private Mesh malhaEsferaPadrao;

    private void Start()
    {
        GerarNuvensIniciais();
    }

    private void Update()
    {
        if (nuvensAtivas.Count == 0) return;

        float meiaLargura = Mathf.Max(1f, tamanhoArea.x * 0.5f);
        float direcao = moverParaDireita ? 1f : -1f;
        float margemMundo = Mathf.Max(0.5f, tamanhoArea.x * margemFadeBorda);

        for (int i = 0; i < nuvensAtivas.Count; i++)
        {
            InstanciaNuvem nuvem = nuvensAtivas[i];
            if (nuvem.raiz == null) continue;

            nuvem.posXLocal += direcao * nuvem.velocidade * Time.deltaTime;

            bool reciclou = false;
            if (moverParaDireita && nuvem.posXLocal > meiaLargura)
            {
                nuvem.posXLocal = -meiaLargura;
                reciclou = true;
            }
            else if (!moverParaDireita && nuvem.posXLocal < -meiaLargura)
            {
                nuvem.posXLocal = meiaLargura;
                reciclou = true;
            }

            if (reciclou)
            {
                SortearParametrosNuvem(nuvem);
                if (reformatarAoReciclar)
                {
                    RandomizarGomos(nuvem);
                }
            }

            float balancoY = Mathf.Sin(Time.time * velocidadeFlutuacao + nuvem.faseBalanco) * amplitudeFlutuacao;
            nuvem.raiz.localPosition = new Vector3(nuvem.posXLocal, nuvem.yBase + balancoY, nuvem.posZLocal);

            float distBorda = meiaLargura - Mathf.Abs(nuvem.posXLocal);
            float fatorFade = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(distBorda / margemMundo));
            nuvem.raiz.localScale = nuvem.escalaAlvo * fatorFade;
        }
    }

    private Mesh ObterMalha()
    {
        if (malhaBaseOpcional != null) return malhaBaseOpcional;

        if (malhaEsferaPadrao == null)
        {
            GameObject temp = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            malhaEsferaPadrao = temp.GetComponent<MeshFilter>().sharedMesh;
            Destroy(temp);
        }

        return malhaEsferaPadrao;
    }

    private void GerarNuvensIniciais()
    {
        LimparNuvens();

        if (materialNuvem == null) return;

        Mesh malha = ObterMalha();
        if (malha == null) return;

        int maxGomos = Mathf.Max(1, Mathf.Max(gomosMinimo, gomosMaximo));
        float meiaLargura = Mathf.Max(1f, tamanhoArea.x * 0.5f);

        for (int i = 0; i < quantidadeNuvens; i++)
        {
            GameObject raizObj = new GameObject("NuvemProcedural_" + i);
            raizObj.transform.SetParent(transform, false);

            InstanciaNuvem nuvem = new InstanciaNuvem
            {
                raiz = raizObj.transform,
                posXLocal = Random.Range(-meiaLargura, meiaLargura),
                faseBalanco = Random.Range(0f, Mathf.PI * 2f)
            };

            for (int g = 0; g < maxGomos; g++)
            {
                GameObject gomoObj = new GameObject("Gomo_" + g);
                gomoObj.transform.SetParent(raizObj.transform, false);

                MeshFilter mf = gomoObj.AddComponent<MeshFilter>();
                mf.sharedMesh = malha;

                MeshRenderer mr = gomoObj.AddComponent<MeshRenderer>();
                mr.sharedMaterial = materialNuvem;
                mr.shadowCastingMode = ShadowCastingMode.Off;
                mr.receiveShadows = false;

                nuvem.gomos.Add(gomoObj.transform);
            }

            SortearParametrosNuvem(nuvem);
            RandomizarGomos(nuvem);

            nuvem.raiz.localPosition = new Vector3(nuvem.posXLocal, nuvem.yBase, nuvem.posZLocal);
            nuvem.raiz.localScale = nuvem.escalaAlvo;
            nuvensAtivas.Add(nuvem);
        }
    }

    private void SortearParametrosNuvem(InstanciaNuvem nuvem)
    {
        float meiaAltura = tamanhoArea.y * 0.5f;
        float meiaProfundidade = tamanhoArea.z * 0.5f;

        nuvem.yBase = Random.Range(-meiaAltura, meiaAltura);
        nuvem.posZLocal = Random.Range(-meiaProfundidade, meiaProfundidade);
        nuvem.velocidade = Random.Range(
            Mathf.Min(velocidadeMinima, velocidadeMaxima),
            Mathf.Max(velocidadeMinima, velocidadeMaxima)
        );
        nuvem.escalaAlvo = new Vector3(
            Random.Range(escalaMinimaNuvem.x, escalaMaximaNuvem.x),
            Random.Range(escalaMinimaNuvem.y, escalaMaximaNuvem.y),
            Random.Range(escalaMinimaNuvem.z, escalaMaximaNuvem.z)
        );

        if (rotacaoAleatoriaY && nuvem.raiz != null)
        {
            nuvem.raiz.localRotation = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);
        }
    }

    private void RandomizarGomos(InstanciaNuvem nuvem)
    {
        int minG = Mathf.Clamp(Mathf.Min(gomosMinimo, gomosMaximo), 1, nuvem.gomos.Count);
        int maxG = Mathf.Clamp(Mathf.Max(gomosMinimo, gomosMaximo), 1, nuvem.gomos.Count);
        int ativos = Random.Range(minG, maxG + 1);

        for (int i = 0; i < nuvem.gomos.Count; i++)
        {
            Transform gomo = nuvem.gomos[i];
            bool ligar = i < ativos;
            gomo.gameObject.SetActive(ligar);
            if (!ligar) continue;

            if (i == 0)
            {
                gomo.localPosition = Vector3.zero;
                gomo.localScale = new Vector3(
                    Random.Range(escalaMaximaGomo.x * 0.85f, escalaMaximaGomo.x * 1.15f),
                    Random.Range(escalaMaximaGomo.y * 0.9f, escalaMaximaGomo.y * 1.15f),
                    Random.Range(escalaMaximaGomo.z * 0.85f, escalaMaximaGomo.z * 1.15f)
                );
            }
            else
            {
                float fatorLateral = (i % 2 == 0 ? 1f : -1f) * Random.Range(0.35f, 1f);
                gomo.localPosition = new Vector3(
                    fatorLateral * espalhamentoGomos.x,
                    Random.Range(-espalhamentoGomos.y * 0.4f, espalhamentoGomos.y),
                    Random.Range(-espalhamentoGomos.z, espalhamentoGomos.z)
                );
                gomo.localScale = new Vector3(
                    Random.Range(escalaMinimaGomo.x, escalaMaximaGomo.x),
                    Random.Range(escalaMinimaGomo.y, escalaMaximaGomo.y),
                    Random.Range(escalaMinimaGomo.z, escalaMaximaGomo.z)
                );
            }

            gomo.localRotation = Quaternion.Euler(
                Random.Range(0f, 360f),
                Random.Range(0f, 360f),
                Random.Range(0f, 360f)
            );
        }
    }

    private void LimparNuvens()
    {
        for (int i = 0; i < nuvensAtivas.Count; i++)
        {
            if (nuvensAtivas[i] != null && nuvensAtivas[i].raiz != null)
            {
                Destroy(nuvensAtivas[i].raiz.gameObject);
            }
        }

        nuvensAtivas.Clear();
    }

    [ContextMenu("Regerar Nuvens Agora")]
    private void ContextRegerarNuvens()
    {
        if (!Application.isPlaying) return;
        GerarNuvensIniciais();
    }

    private void DesenharCaixaGizmo()
    {
        Gizmos.matrix = transform.localToWorldMatrix;
        Gizmos.color = new Color(0.45f, 0.85f, 1f, 0.14f);
        Gizmos.DrawCube(Vector3.zero, tamanhoArea);
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireCube(Vector3.zero, tamanhoArea);

        float dir = moverParaDireita ? 1f : -1f;
        Vector3 inicio = new Vector3(-dir * tamanhoArea.x * 0.25f, 0f, 0f);
        Vector3 fim = new Vector3(dir * tamanhoArea.x * 0.25f, 0f, 0f);
        Gizmos.color = Color.yellow;
        Gizmos.DrawLine(inicio, fim);
        Gizmos.DrawWireSphere(fim, 0.9f);
        Gizmos.matrix = Matrix4x4.identity;
    }

    private void OnDrawGizmos()
    {
        if (!mostrarGizmos || !mostrarGizmosSempre) return;
        DesenharCaixaGizmo();
    }

    private void OnDrawGizmosSelected()
    {
        if (!mostrarGizmos || mostrarGizmosSempre) return;
        DesenharCaixaGizmo();
    }
}