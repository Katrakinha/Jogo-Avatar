using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

public class MescladorEstradaAvatar : MonoBehaviour
{
    [Header("Shaders")]
    [SerializeField] private Shader shaderEstradaAlvo;
    [SerializeField] private Shader shaderProfundidade;

    [Header("Configuracao")]
    [SerializeField] private bool incluirFilhos = true;
    [SerializeField] private bool buscarNaCenaTodaSeVazio = false;
    [SerializeField, Range(0.01f, 0.5f)] private float corteFadeProfundidade = 0.05f;
    [SerializeField] private bool sincronizarAoVivoNoEditor = true;

    private struct ParPrepass
    {
        public Material origem;
        public Material prepass;
        public MeshFilter filtroOrigem;
        public MeshFilter filtroClone;
        public MeshRenderer rendererOrigem;
        public MeshRenderer rendererClone;
    }

    private readonly List<ParPrepass> pares = new List<ParPrepass>();

    private static readonly int IdEscalaLargura = Shader.PropertyToID("_EscalaLarguraCachoeira");
    private static readonly int IdEscalaAltura = Shader.PropertyToID("_EscalaAlturaCachoeira");
    private static readonly int IdVelocidade = Shader.PropertyToID("_VelocidadeCachoeira");
    private static readonly int IdModoFade = Shader.PropertyToID("_ModoFade");
    private static readonly int IdInicioFade = Shader.PropertyToID("_InicioFade");
    private static readonly int IdFimFade = Shader.PropertyToID("_FimFade");
    private static readonly int IdIrregularidade = Shader.PropertyToID("_IrregularidadeFade");
    private static readonly int IdCorteProfundidade = Shader.PropertyToID("_CorteProfundidade");

    private void Awake()
    {
        if (shaderEstradaAlvo == null)
        {
            shaderEstradaAlvo = Shader.Find("Custom/EstradaAvatarEnergia");
        }

        if (shaderProfundidade == null)
        {
            shaderProfundidade = Shader.Find("Custom/EstradaAvatarProfundidade");
        }

        if (shaderEstradaAlvo == null || shaderProfundidade == null)
        {
            Debug.LogWarning("[MescladorEstradaAvatar] Shaders Custom/EstradaAvatarEnergia ou Custom/EstradaAvatarProfundidade nao encontrados.");
            return;
        }

        MontarPrepasses();
    }

    private void LateUpdate()
    {
        for (int i = 0; i < pares.Count; i++)
        {
            ParPrepass par = pares[i];
            if (par.rendererOrigem == null || par.rendererClone == null) continue;

            bool ativo = par.rendererOrigem.enabled && par.rendererOrigem.gameObject.activeInHierarchy;
            if (par.rendererClone.enabled != ativo)
            {
                par.rendererClone.enabled = ativo;
            }

            if (par.filtroOrigem != null && par.filtroClone != null && par.filtroClone.sharedMesh != par.filtroOrigem.sharedMesh)
            {
                par.filtroClone.sharedMesh = par.filtroOrigem.sharedMesh;
            }

            if (sincronizarAoVivoNoEditor && Application.isEditor)
            {
                CopiarPropriedades(par.origem, par.prepass);
            }
        }
    }

    private void OnDestroy()
    {
        for (int i = 0; i < pares.Count; i++)
        {
            if (pares[i].prepass != null)
            {
                Destroy(pares[i].prepass);
            }
        }
        pares.Clear();
    }

    private void MontarPrepasses()
    {
        MeshRenderer[] renderers;

        if (buscarNaCenaTodaSeVazio)
        {
            renderers = FindObjectsByType<MeshRenderer>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        }
        else if (incluirFilhos)
        {
            renderers = GetComponentsInChildren<MeshRenderer>(true);
        }
        else
        {
            MeshRenderer local = GetComponent<MeshRenderer>();
            renderers = local != null ? new[] { local } : System.Array.Empty<MeshRenderer>();
        }

        for (int i = 0; i < renderers.Length; i++)
        {
            MeshRenderer mr = renderers[i];
            if (mr == null) continue;

            Material matOrigem = mr.sharedMaterial;
            if (matOrigem == null || matOrigem.shader != shaderEstradaAlvo) continue;

            MeshFilter mf = mr.GetComponent<MeshFilter>();
            if (mf == null || mf.sharedMesh == null) continue;

            GameObject clone = new GameObject(mr.gameObject.name + "_PrepassProfundidade");
            clone.layer = mr.gameObject.layer;
            clone.transform.SetParent(mr.transform, false);
            clone.transform.localPosition = Vector3.zero;
            clone.transform.localRotation = Quaternion.identity;
            clone.transform.localScale = Vector3.one;

            MeshFilter mfClone = clone.AddComponent<MeshFilter>();
            mfClone.sharedMesh = mf.sharedMesh;

            MeshRenderer mrClone = clone.AddComponent<MeshRenderer>();
            mrClone.shadowCastingMode = ShadowCastingMode.Off;
            mrClone.receiveShadows = false;
            mrClone.lightProbeUsage = LightProbeUsage.Off;
            mrClone.reflectionProbeUsage = ReflectionProbeUsage.Off;

            Material matPrepass = new Material(shaderProfundidade);
            CopiarPropriedades(matOrigem, matPrepass);
            mrClone.sharedMaterial = matPrepass;

            pares.Add(new ParPrepass
            {
                origem = matOrigem,
                prepass = matPrepass,
                filtroOrigem = mf,
                filtroClone = mfClone,
                rendererOrigem = mr,
                rendererClone = mrClone
            });
        }
    }

    private void CopiarPropriedades(Material origem, Material destino)
    {
        if (origem == null || destino == null) return;

        destino.SetFloat(IdEscalaLargura, origem.GetFloat(IdEscalaLargura));
        destino.SetFloat(IdEscalaAltura, origem.GetFloat(IdEscalaAltura));
        destino.SetFloat(IdVelocidade, origem.GetFloat(IdVelocidade));
        destino.SetFloat(IdModoFade, origem.GetFloat(IdModoFade));
        destino.SetFloat(IdInicioFade, origem.GetFloat(IdInicioFade));
        destino.SetFloat(IdFimFade, origem.GetFloat(IdFimFade));
        destino.SetFloat(IdIrregularidade, origem.GetFloat(IdIrregularidade));
        destino.SetFloat(IdCorteProfundidade, corteFadeProfundidade);
    }
}