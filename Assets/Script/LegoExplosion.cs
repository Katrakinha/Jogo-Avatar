using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class LegoExplosion : MonoBehaviour
{
    [Header("Configuracao")]
    public LegoDeathData deathData;
    public Renderer[] renderersCorpo;

    [Header("Respawn (Player)")]
    [SerializeField] private bool esconderTodosRenderersFilhosNoRespawn = true;

    private Color[] coresOriginais;
    private readonly List<Renderer> renderersEscondidos = new List<Renderer>();
    private readonly List<Mesh> meshesTemporarias = new List<Mesh>();
    private Coroutine rotinaPiscar;

    void Start()
    {
        GuardarCoresOriginais();
    }

    private void OnDestroy()
    {
        LimparMeshesTemporarias();
    }

    public void PiscarVermelho()
    {
        if (deathData == null || renderersCorpo == null) return;

        GarantirCoresOriginais();
        if (rotinaPiscar != null) StopCoroutine(rotinaPiscar);
        rotinaPiscar = StartCoroutine(RotinaPiscar());
    }

    private IEnumerator RotinaPiscar()
    {
        for (int i = 0; i < renderersCorpo.Length; i++)
        {
            if (renderersCorpo[i] != null)
            {
                renderersCorpo[i].material.color = deathData.corDano;
            }
        }

        yield return new WaitForSeconds(deathData.tempoPiscar);

        RestaurarCoresOriginais();
        rotinaPiscar = null;
    }

    public void Explodir()
    {
        if (deathData == null) return;

        GarantirCoresOriginais();
        if (rotinaPiscar != null)
        {
            StopCoroutine(rotinaPiscar);
            rotinaPiscar = null;
        }

        Vector3 centroExplosao = transform.position + (Vector3.up * 0.5f);

        for (int i = 0; i < renderersCorpo.Length; i++)
        {
            if (renderersCorpo[i] != null)
            {
                if (coresOriginais != null && i < coresOriginais.Length)
                {
                    renderersCorpo[i].material.color = coresOriginais[i];
                }

                GameObject peca = renderersCorpo[i].gameObject;
                peca.transform.SetParent(null);

                ConfigurarFisicaPeca(peca, centroExplosao);
            }
        }

        Destroy(gameObject);
    }

    public void ExplodirParaRespawn()
    {
        if (deathData == null) return;

        GarantirCoresOriginais();
        if (rotinaPiscar != null)
        {
            StopCoroutine(rotinaPiscar);
            rotinaPiscar = null;
        }

        RestaurarCoresOriginais();

        Vector3 centroExplosao = transform.position + (Vector3.up * 0.5f);

        if (renderersCorpo != null)
        {
            for (int i = 0; i < renderersCorpo.Length; i++)
            {
                Renderer r = renderersCorpo[i];
                if (r == null || !r.gameObject.activeInHierarchy) continue;

                CriarPecaClonadaExplosiva(r, centroExplosao);
            }
        }

        EsconderCorpoOriginal();
    }

    public void RestaurarCorpoAposRespawn()
    {
        for (int i = 0; i < renderersEscondidos.Count; i++)
        {
            if (renderersEscondidos[i] != null)
            {
                renderersEscondidos[i].enabled = true;
            }
        }

        renderersEscondidos.Clear();
        RestaurarCoresOriginais();
    }

    private void CriarPecaClonadaExplosiva(Renderer rendererOriginal, Vector3 centroExplosao)
    {
        GameObject clone = new GameObject(rendererOriginal.gameObject.name + "_LegoClone");
        clone.transform.position = rendererOriginal.transform.position;
        clone.transform.rotation = rendererOriginal.transform.rotation;

        MeshFilter mfClone = clone.AddComponent<MeshFilter>();
        MeshRenderer mrClone = clone.AddComponent<MeshRenderer>();

        if (rendererOriginal is SkinnedMeshRenderer smr)
        {
            Mesh meshAssada = new Mesh();
            smr.BakeMesh(meshAssada, true);
            meshesTemporarias.Add(meshAssada);

            mfClone.sharedMesh = meshAssada;
            clone.transform.localScale = Vector3.one;
            mrClone.sharedMaterials = smr.sharedMaterials;
        }
        else
        {
            MeshFilter mfOriginal = rendererOriginal.GetComponent<MeshFilter>();
            if (mfOriginal == null || mfOriginal.sharedMesh == null)
            {
                Destroy(clone);
                return;
            }

            mfClone.sharedMesh = mfOriginal.sharedMesh;
            clone.transform.localScale = rendererOriginal.transform.lossyScale;
            mrClone.sharedMaterials = rendererOriginal.sharedMaterials;
        }

        ConfigurarFisicaPeca(clone, centroExplosao);
    }

    private void ConfigurarFisicaPeca(GameObject peca, Vector3 centroExplosao)
    {
        Rigidbody rbPeca = peca.AddComponent<Rigidbody>();
        rbPeca.mass = deathData.pesoPecas;

        string nomePeca = peca.name.ToLower();
        if (nomePeca.Contains("cabeça") || nomePeca.Contains("cabeca") || nomePeca.Contains("head"))
        {
            SphereCollider sc = peca.AddComponent<SphereCollider>();
            sc.radius = sc.radius * 0.6f;
        }
        else
        {
            BoxCollider bc = peca.AddComponent<BoxCollider>();
            bc.size = bc.size * 0.6f;
        }

        rbPeca.AddExplosionForce(
            deathData.forcaExplosao,
            centroExplosao,
            deathData.raioExplosao,
            deathData.impulsoParaCima
        );

        float tempoSumir = Random.Range(deathData.tempoSumirPecasMin, deathData.tempoSumirPecasMax);
        Destroy(peca, Mathf.Max(0.2f, tempoSumir));
    }

    private void EsconderCorpoOriginal()
    {
        renderersEscondidos.Clear();

        if (esconderTodosRenderersFilhosNoRespawn)
        {
            Renderer[] todos = GetComponentsInChildren<Renderer>(false);
            for (int i = 0; i < todos.Length; i++)
            {
                if (todos[i] != null && todos[i].enabled)
                {
                    todos[i].enabled = false;
                    renderersEscondidos.Add(todos[i]);
                }
            }
            return;
        }

        if (renderersCorpo == null) return;

        for (int i = 0; i < renderersCorpo.Length; i++)
        {
            if (renderersCorpo[i] != null && renderersCorpo[i].enabled)
            {
                renderersCorpo[i].enabled = false;
                renderersEscondidos.Add(renderersCorpo[i]);
            }
        }
    }

    private void GuardarCoresOriginais()
    {
        if (renderersCorpo == null || renderersCorpo.Length == 0) return;

        coresOriginais = new Color[renderersCorpo.Length];
        for (int i = 0; i < renderersCorpo.Length; i++)
        {
            if (renderersCorpo[i] != null)
            {
                coresOriginais[i] = renderersCorpo[i].material.color;
            }
        }
    }

    private void GarantirCoresOriginais()
    {
        if (coresOriginais == null || (renderersCorpo != null && coresOriginais.Length != renderersCorpo.Length))
        {
            GuardarCoresOriginais();
        }
    }

    private void RestaurarCoresOriginais()
    {
        if (renderersCorpo == null || coresOriginais == null) return;

        int limite = Mathf.Min(renderersCorpo.Length, coresOriginais.Length);
        for (int i = 0; i < limite; i++)
        {
            if (renderersCorpo[i] != null)
            {
                renderersCorpo[i].material.color = coresOriginais[i];
            }
        }
    }

    private void LimparMeshesTemporarias()
    {
        for (int i = 0; i < meshesTemporarias.Count; i++)
        {
            if (meshesTemporarias[i] != null)
            {
                Destroy(meshesTemporarias[i]);
            }
        }

        meshesTemporarias.Clear();
    }
}