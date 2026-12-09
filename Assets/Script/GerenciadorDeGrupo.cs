using System;
using System.Collections;
using System.Collections.Generic;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.InputSystem;

public class GerenciadorDeGrupo : MonoBehaviour
{
    public static GerenciadorDeGrupo Instance { get; private set; }

    public event Action<IdentidadePersonagem> AoTrocarPersonagem;

    [Header("Atores do Palco")]
    public List<IdentidadePersonagem> personagensNaParty;

    [Header("Direção de Câmera")]
    public CinemachineCamera cameraDoJogo;

    [Header("Controle")]
    public InputActionReference controleTrocarPersonagem;

    [Header("Efeitos Visuais de Troca")]
    [Tooltip("Arraste a partícula voadora (Efeito_Navi) da cena para cá")]
    public ParticleSystem particulaNavi;
    [Tooltip("Tempo em segundos que a Navi demora para voar de um boneco ao outro")]
    public float tempoDeVoo = 0.5f;

    private int indiceAtual = 0;
    private bool trocando = false;

    public IdentidadePersonagem PersonagemAtivo
    {
        get
        {
            if (personagensNaParty == null || personagensNaParty.Count == 0) return null;
            if (indiceAtual < 0 || indiceAtual >= personagensNaParty.Count) return null;
            return personagensNaParty[indiceAtual];
        }
    }

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
    }

    void Start()
    {
        if (particulaNavi != null) particulaNavi.Stop();
        if (personagensNaParty != null && personagensNaParty.Count > 0)
        {
            AtivarPersonagem(indiceAtual, false);
        }
    }

    void OnEnable()
    {
        if (controleTrocarPersonagem != null) controleTrocarPersonagem.action.Enable();
    }

    void OnDisable()
    {
        if (controleTrocarPersonagem != null) controleTrocarPersonagem.action.Disable();
    }

    void Update()
    {
        if (!GameplayLockManager.EstaLiberado(MecanicaJogo.TrocaPersonagem)) return;

        if (controleTrocarPersonagem != null && controleTrocarPersonagem.action.WasPressedThisFrame())
        {
            if (!trocando)
            {
                TrocarParaProximo();
            }
        }
    }

    private void TrocarParaProximo()
    {
        if (personagensNaParty == null || personagensNaParty.Count <= 1) return;

        int indiceAntigo = indiceAtual;

        indiceAtual++;
        if (indiceAtual >= personagensNaParty.Count)
        {
            indiceAtual = 0;
        }

        IdentidadePersonagem liderAntigo = personagensNaParty[indiceAntigo];
        IdentidadePersonagem novoLider = personagensNaParty[indiceAtual];

        if (particulaNavi != null && liderAntigo != null && novoLider != null && liderAntigo.pontoDeCamera != null && novoLider.pontoDeCamera != null)
        {
            StartCoroutine(VooDaNavi(liderAntigo.pontoDeCamera.position, novoLider));
        }

        AtivarPersonagem(indiceAtual, true);
        AoTrocarPersonagem?.Invoke(novoLider);
    }

    private void AtivarPersonagem(int indiceParaAtivar, bool tocarEfeitoVisual)
    {
        if (personagensNaParty == null || personagensNaParty.Count == 0) return;

        for (int i = 0; i < personagensNaParty.Count; i++)
        {
            if (personagensNaParty[i] != null)
            {
                personagensNaParty[i].isPlayerControlled = (i == indiceParaAtivar);
            }
        }

        IdentidadePersonagem liderAtivo = personagensNaParty[indiceParaAtivar];

        if (cameraDoJogo != null && liderAtivo != null)
        {
            cameraDoJogo.Follow = liderAtivo.pontoDeCamera;
            cameraDoJogo.LookAt = liderAtivo.pontoDeCamera;
        }

        if (tocarEfeitoVisual && particulaNavi == null && liderAtivo != null)
        {
            if (liderAtivo.particulaSimboloChao != null) liderAtivo.particulaSimboloChao.Play();
        }
    }

    private IEnumerator VooDaNavi(Vector3 posicaoInicial, IdentidadePersonagem destino)
    {
        trocando = true;

        particulaNavi.transform.position = posicaoInicial;
        particulaNavi.Play();

        float tempoDecorrido = 0f;

        while (tempoDecorrido < tempoDeVoo)
        {
            if (destino == null || destino.pontoDeCamera == null) break;

            tempoDecorrido += Time.deltaTime;
            float porcentagem = tempoDecorrido / tempoDeVoo;
            float suavizacao = Mathf.SmoothStep(0f, 1f, porcentagem);

            particulaNavi.transform.position = Vector3.Lerp(posicaoInicial, destino.pontoDeCamera.position, suavizacao);

            yield return null;
        }

        particulaNavi.Stop();

        if (destino != null && destino.particulaSimboloChao != null)
        {
            destino.particulaSimboloChao.Play();
        }

        trocando = false;
    }
}