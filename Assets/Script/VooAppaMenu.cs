using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public class FaixaVooAppa
{
    public string nome = "Faixa Meio";
    public Transform pontoA;
    public Transform pontoB;
    [Min(0.1f)] public float multiplicadorVelocidade = 1f;
}

public class VooAppaMenu : MonoBehaviour
{
    [Header("Modelo Visual do Appa")]
    [SerializeField] private Transform modeloVisual;
    [SerializeField] private Vector3 offsetRotacaoModelo = Vector3.zero;
    [SerializeField] private bool esconderEntreVoos = true;

    [Header("3 Faixas de Altura (Cima, Meio e Baixo)")]
    [SerializeField] private List<FaixaVooAppa> faixasDeVoo = new List<FaixaVooAppa>();
    [SerializeField] private bool sortearDirecao = true;
    [SerializeField] private bool evitarRepetirFaixaSeguida = true;

    [Header("Ritmo e Movimento de Voo")]
    [SerializeField, Min(0f)] private float atrasoPrimeiroVoo = 4f;
    [SerializeField, Min(1f)] private float tempoMinimoEntreVoos = 12f;
    [SerializeField, Min(1f)] private float tempoMaximoEntreVoos = 24f;
    [SerializeField, Min(0.5f)] private float velocidadeBase = 12f;
    [SerializeField] private float amplitudeBalancoVertical = 0.65f;
    [SerializeField] private float frequenciaBalancoVertical = 1.6f;
    [SerializeField] private float inclinacaoLateralBalanco = 6f;
    [SerializeField] private float inclinacaoVerticalBalanco = 4f;

    [Header("Gizmos")]
    [SerializeField] private bool mostrarGizmos = true;

    private Coroutine rotinaCiclo;
    private int ultimoIndiceFaixa = -1;
    private Vector3 posLocalBaseVisual;
    private Quaternion rotLocalBaseVisual;
    private bool emVoo;

    public bool EmVoo => emVoo;

    private void Awake()
    {
        if (modeloVisual != null)
        {
            posLocalBaseVisual = modeloVisual.localPosition;
            rotLocalBaseVisual = modeloVisual.localRotation;
        }
    }

    private void OnEnable()
    {
        if (esconderEntreVoos)
        {
            DefinirVisibilidade(false);
        }

        rotinaCiclo = StartCoroutine(RotinaLoopVoos());
    }

    private void OnDisable()
    {
        if (rotinaCiclo != null)
        {
            StopCoroutine(rotinaCiclo);
            rotinaCiclo = null;
        }

        emVoo = false;
    }

    public void DispararVooImediato()
    {
        if (!Application.isPlaying) return;

        if (rotinaCiclo != null)
        {
            StopCoroutine(rotinaCiclo);
        }

        rotinaCiclo = StartCoroutine(RotinaLoopVoos(true));
    }

    private IEnumerator RotinaLoopVoos(bool iniciarJa = false)
    {
        if (!iniciarJa && atrasoPrimeiroVoo > 0f)
        {
            yield return new WaitForSeconds(atrasoPrimeiroVoo);
        }

        while (true)
        {
            FaixaVooAppa faixa = SortearFaixaValida();
            if (faixa != null)
            {
                yield return StartCoroutine(RotinaCruzarFaixa(faixa));
            }

            float espera = UnityEngine.Random.Range(
                Mathf.Min(tempoMinimoEntreVoos, tempoMaximoEntreVoos),
                Mathf.Max(tempoMinimoEntreVoos, tempoMaximoEntreVoos)
            );
            yield return new WaitForSeconds(espera);
        }
    }

    private IEnumerator RotinaCruzarFaixa(FaixaVooAppa faixa)
    {
        bool inverter = sortearDirecao && UnityEngine.Random.value > 0.5f;
        Vector3 origem = inverter ? faixa.pontoB.position : faixa.pontoA.position;
        Vector3 destino = inverter ? faixa.pontoA.position : faixa.pontoB.position;

        float distancia = Vector3.Distance(origem, destino);
        if (distancia < 0.1f) yield break;

        float velocidade = Mathf.Max(0.5f, velocidadeBase * faixa.multiplicadorVelocidade);
        float duracao = distancia / velocidade;

        Vector3 direcao = (destino - origem).normalized;
        transform.position = origem;
        transform.rotation = Quaternion.LookRotation(direcao, Vector3.up);

        emVoo = true;
        DefinirVisibilidade(true);

        float tempo = 0f;
        float faseInicial = UnityEngine.Random.Range(0f, Mathf.PI * 2f);

        while (tempo < duracao)
        {
            tempo += Time.deltaTime;
            float t = Mathf.Clamp01(tempo / duracao);
            Vector3 posBase = Vector3.Lerp(origem, destino, t);

            float onda = Mathf.Sin(tempo * frequenciaBalancoVertical + faseInicial);
            float derivada = Mathf.Cos(tempo * frequenciaBalancoVertical + faseInicial);

            if (modeloVisual != null)
            {
                transform.position = posBase;
                modeloVisual.localPosition = posLocalBaseVisual + Vector3.up * (onda * amplitudeBalancoVertical);
                Quaternion balanco = Quaternion.Euler(
                    -derivada * inclinacaoVerticalBalanco,
                    0f,
                    onda * inclinacaoLateralBalanco
                );
                modeloVisual.localRotation = rotLocalBaseVisual * Quaternion.Euler(offsetRotacaoModelo) * balanco;
            }
            else
            {
                transform.position = posBase + Vector3.up * (onda * amplitudeBalancoVertical);
                Quaternion balanco = Quaternion.Euler(
                    -derivada * inclinacaoVerticalBalanco,
                    0f,
                    onda * inclinacaoLateralBalanco
                );
                transform.rotation = Quaternion.LookRotation(direcao, Vector3.up) * Quaternion.Euler(offsetRotacaoModelo) * balanco;
            }

            yield return null;
        }

        emVoo = false;
        if (esconderEntreVoos)
        {
            DefinirVisibilidade(false);
        }
    }

    private FaixaVooAppa SortearFaixaValida()
    {
        if (faixasDeVoo == null || faixasDeVoo.Count == 0) return null;

        List<int> indicesValidos = new List<int>();
        for (int i = 0; i < faixasDeVoo.Count; i++)
        {
            FaixaVooAppa f = faixasDeVoo[i];
            if (f != null && f.pontoA != null && f.pontoB != null)
            {
                indicesValidos.Add(i);
            }
        }

        if (indicesValidos.Count == 0) return null;

        if (evitarRepetirFaixaSeguida && indicesValidos.Count > 1 && ultimoIndiceFaixa >= 0)
        {
            indicesValidos.Remove(ultimoIndiceFaixa);
        }

        int escolhido = indicesValidos[UnityEngine.Random.Range(0, indicesValidos.Count)];
        ultimoIndiceFaixa = escolhido;
        return faixasDeVoo[escolhido];
    }

    private void DefinirVisibilidade(bool visivel)
    {
        if (modeloVisual != null && modeloVisual != transform)
        {
            modeloVisual.gameObject.SetActive(visivel);
            return;
        }

        Renderer[] renderers = GetComponentsInChildren<Renderer>(true);
        for (int i = 0; i < renderers.Length; i++)
        {
            if (renderers[i] != null)
            {
                renderers[i].enabled = visivel;
            }
        }
    }

    [ContextMenu("Disparar Voo Agora")]
    private void ContextDispararVoo()
    {
        DispararVooImediato();
    }

    private void OnDrawGizmos()
    {
        if (!mostrarGizmos || faixasDeVoo == null) return;

        Color[] coresFaixas =
        {
            new Color(0.25f, 0.90f, 1.00f, 0.85f),
            new Color(1.00f, 0.85f, 0.25f, 0.85f),
            new Color(1.00f, 0.45f, 0.75f, 0.85f)
        };

        for (int i = 0; i < faixasDeVoo.Count; i++)
        {
            FaixaVooAppa f = faixasDeVoo[i];
            if (f == null || f.pontoA == null || f.pontoB == null) continue;

            Gizmos.color = coresFaixas[i % coresFaixas.Length];
            Gizmos.DrawLine(f.pontoA.position, f.pontoB.position);
            Gizmos.DrawWireSphere(f.pontoA.position, 0.8f);
            Gizmos.DrawWireSphere(f.pontoB.position, 0.8f);
        }
    }
}