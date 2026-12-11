using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class AangVooMenuController : MonoBehaviour
{
    [Header("Referencias Principais")]
    [SerializeField] private Animator animatorAang;
    [SerializeField] private GameObject objetoPlanador;
    [SerializeField] private bool desativarPlanadorNoInicio = true;
    [SerializeField] private MenuPrincipalController menuController;
    [SerializeField] private Camera cameraMenu;

    [Header("Animacoes Extras de Idle (Opcional)")]
    [SerializeField] private List<string> triggersAnimacoesExtras = new List<string>();
    [SerializeField, Min(1f)] private float tempoMinimoEntreExtras = 7f;
    [SerializeField, Min(1f)] private float tempoMaximoEntreExtras = 15f;
    [SerializeField] private bool evitarRepetirExtraSeguido = true;

    [Header("Triggers do Animator no Voo")]
    [SerializeField] private string triggerPulo = "Pular";
    [SerializeField] private string triggerPlanador = "Planar";

    [Header("Trajetoria do Pulo e Planador")]
    [SerializeField] private Transform pontoAberturaPlanador;
    [SerializeField] private Transform pontoDestinoVoo;
    [SerializeField, Min(0.1f)] private float duracaoPulo = 0.65f;
    [SerializeField] private float alturaArcoPulo = 1.6f;
    [SerializeField, Min(0.2f)] private float duracaoVoo = 2.6f;
    [SerializeField, Range(0.1f, 1f)] private float progressoVooParaIniciarFade = 0.65f;
    [SerializeField] private float amplitudeBalancoVoo = 0.35f;
    [SerializeField] private float frequenciaBalancoVoo = 2.2f;
    [SerializeField, Range(-90f, 90f)] private float anguloDeitarPlanando = 70f;
    [SerializeField, Min(0.5f)] private float velocidadeDeitar = 7f;
    [SerializeField] private float inclinacaoLateralVoo = 8f;
    [SerializeField] private bool ajustarRotacaoLocalPlanador = false;
    [SerializeField] private Vector3 rotacaoLocalPlanador = Vector3.zero;

    [Header("Camera Acompanhando o Voo")]
    [SerializeField] private bool seguirAangComCamera = true;
    [SerializeField] private Vector3 offsetCameraVoo = new Vector3(0f, 1.8f, -5.5f);
    [SerializeField] private Vector3 offsetOlharAang = new Vector3(0f, 0.9f, 0f);
    [SerializeField, Min(0.1f)] private float velocidadeMovimentoCamera = 3.5f;
    [SerializeField, Min(0.1f)] private float velocidadeRotacaoCamera = 5f;

    [Header("Gizmos")]
    [SerializeField] private bool mostrarGizmos = true;
    [SerializeField] private bool mostrarGizmosSempre = true;

    private Coroutine rotinaExtras;
    private Coroutine rotinaVoo;
    private int ultimoIndiceExtra = -1;
    private bool iniciouVoo;

    private void Awake()
    {
        if (animatorAang == null)
        {
            animatorAang = GetComponentInChildren<Animator>();
        }

        if (cameraMenu == null)
        {
            cameraMenu = Camera.main;
        }

        if (menuController == null)
        {
            menuController = FindFirstObjectByType<MenuPrincipalController>();
        }

        if (desativarPlanadorNoInicio && objetoPlanador != null)
        {
            objetoPlanador.SetActive(false);
        }
    }

    private void OnEnable()
    {
        if (!iniciouVoo)
        {
            rotinaExtras = StartCoroutine(RotinaAnimacoesExtras());
        }
    }

    private void OnDisable()
    {
        PararRotinaExtras();

        if (rotinaVoo != null)
        {
            StopCoroutine(rotinaVoo);
            rotinaVoo = null;
        }
    }

    public void IniciarSequenciaVoo()
    {
        if (iniciouVoo) return;

        iniciouVoo = true;
        PararRotinaExtras();
        rotinaVoo = StartCoroutine(RotinaVooCompleto());
    }

    public void DispararAnimacaoExtraAgora()
    {
        if (iniciouVoo || animatorAang == null) return;

        List<string> validos = ObterTriggersExtrasValidos();
        if (validos.Count == 0) return;

        int indice = SortearIndiceExtra(validos.Count);
        ultimoIndiceExtra = indice;
        animatorAang.SetTrigger(validos[indice]);
    }

    private IEnumerator RotinaAnimacoesExtras()
    {
        while (!iniciouVoo)
        {
            float espera = Random.Range(
                Mathf.Min(tempoMinimoEntreExtras, tempoMaximoEntreExtras),
                Mathf.Max(tempoMinimoEntreExtras, tempoMaximoEntreExtras)
            );
            yield return new WaitForSeconds(espera);

            if (iniciouVoo) yield break;

            DispararAnimacaoExtraAgora();
        }
    }

    private IEnumerator RotinaVooCompleto()
    {
        Vector3 posInicio = transform.position;
        Quaternion rotInicio = transform.rotation;

        Vector3 posAbertura = pontoAberturaPlanador != null
            ? pontoAberturaPlanador.position
            : posInicio + transform.forward * 4f + Vector3.up * 2.2f;

        Vector3 posDestino = pontoDestinoVoo != null
            ? pontoDestinoVoo.position
            : posAbertura + transform.forward * 35f + Vector3.down * 3f;

        Vector3 dirHorizontal = posDestino - posAbertura;
        dirHorizontal.y = 0f;
        Quaternion rotacaoBaseVoo = dirHorizontal.sqrMagnitude > 0.001f
            ? Quaternion.LookRotation(dirHorizontal.normalized, Vector3.up)
            : rotInicio;

        if (animatorAang != null && !string.IsNullOrWhiteSpace(triggerPulo))
        {
            animatorAang.SetTrigger(triggerPulo);
        }

        float tempo = 0f;
        float duracaoPuloSegura = Mathf.Max(0.1f, duracaoPulo);
        while (tempo < duracaoPuloSegura)
        {
            tempo += Time.deltaTime;
            float t = Mathf.Clamp01(tempo / duracaoPuloSegura);
            float suave = Mathf.SmoothStep(0f, 1f, t);

            Vector3 posAtual = Vector3.Lerp(posInicio, posAbertura, suave);
            posAtual.y += Mathf.Sin(t * Mathf.PI) * alturaArcoPulo;

            transform.position = posAtual;
            transform.rotation = Quaternion.Slerp(rotInicio, rotacaoBaseVoo, suave);

            AtualizarCameraVoo(rotacaoBaseVoo);
            yield return null;
        }

        transform.position = posAbertura;

        if (objetoPlanador != null)
        {
            objetoPlanador.SetActive(true);
            if (ajustarRotacaoLocalPlanador)
            {
                objetoPlanador.transform.localRotation = Quaternion.Euler(rotacaoLocalPlanador);
            }
        }

        if (animatorAang != null && !string.IsNullOrWhiteSpace(triggerPlanador))
        {
            animatorAang.SetTrigger(triggerPlanador);
        }

        Vector3 vetorVoo = posDestino - posAbertura;
        Vector3 direcaoVoo = vetorVoo.sqrMagnitude > 0.001f ? vetorVoo.normalized : transform.forward;
        float velocidadeContinuacao = vetorVoo.magnitude / Mathf.Max(0.2f, duracaoVoo);
        Quaternion rotacaoPlanando = Quaternion.LookRotation(direcaoVoo, Vector3.up);

        bool fadeDisparado = false;
        tempo = 0f;
        float duracaoVooSegura = Mathf.Max(0.2f, duracaoVoo);

        while (tempo < duracaoVooSegura)
        {
            tempo += Time.deltaTime;
            float t = Mathf.Clamp01(tempo / duracaoVooSegura);

            Vector3 posAtual = Vector3.Lerp(posAbertura, posDestino, t);
            float onda = Mathf.Sin(tempo * frequenciaBalancoVoo);
            posAtual.y += onda * amplitudeBalancoVoo;

            transform.position = posAtual;
            AplicarRotacaoPlanando(rotacaoPlanando, onda);
            AtualizarCameraVoo(rotacaoBaseVoo);

            if (!fadeDisparado && t >= progressoVooParaIniciarFade)
            {
                fadeDisparado = true;
                if (menuController != null)
                {
                    menuController.ConcluirTransicaoECarregarCena();
                }
            }

            yield return null;
        }

        if (!fadeDisparado && menuController != null)
        {
            menuController.ConcluirTransicaoECarregarCena();
        }

        while (true)
        {
            tempo += Time.deltaTime;
            float onda = Mathf.Sin(tempo * frequenciaBalancoVoo);
            transform.position += direcaoVoo * (velocidadeContinuacao * Time.deltaTime);
            AplicarRotacaoPlanando(rotacaoPlanando, onda);
            AtualizarCameraVoo(rotacaoBaseVoo);
            yield return null;
        }
    }

    private void AplicarRotacaoPlanando(Quaternion rotacaoPlanando, float onda)
    {
        Quaternion posePlanador = Quaternion.Euler(
            anguloDeitarPlanando,
            0f,
            onda * inclinacaoLateralVoo
        );

        float tRot = 1f - Mathf.Exp(-velocidadeDeitar * Time.deltaTime);
        transform.rotation = Quaternion.Slerp(transform.rotation, rotacaoPlanando * posePlanador, tRot);

        if (ajustarRotacaoLocalPlanador && objetoPlanador != null)
        {
            objetoPlanador.transform.localRotation = Quaternion.Euler(rotacaoLocalPlanador);
        }
    }

    private void AtualizarCameraVoo(Quaternion rotacaoReferencia)
    {
        if (!seguirAangComCamera || cameraMenu == null) return;

        float tPos = 1f - Mathf.Exp(-velocidadeMovimentoCamera * Time.deltaTime);
        float tRot = 1f - Mathf.Exp(-velocidadeRotacaoCamera * Time.deltaTime);

        Vector3 posAlvo = transform.position + rotacaoReferencia * offsetCameraVoo;
        cameraMenu.transform.position = Vector3.Lerp(cameraMenu.transform.position, posAlvo, tPos);

        Vector3 alvoOlhar = transform.position + offsetOlharAang;
        Vector3 dirOlhar = alvoOlhar - cameraMenu.transform.position;
        if (dirOlhar.sqrMagnitude > 0.001f)
        {
            Quaternion rotAlvo = Quaternion.LookRotation(dirOlhar.normalized, Vector3.up);
            cameraMenu.transform.rotation = Quaternion.Slerp(cameraMenu.transform.rotation, rotAlvo, tRot);
        }
    }

    private List<string> ObterTriggersExtrasValidos()
    {
        List<string> lista = new List<string>();
        if (triggersAnimacoesExtras == null) return lista;

        for (int i = 0; i < triggersAnimacoesExtras.Count; i++)
        {
            if (!string.IsNullOrWhiteSpace(triggersAnimacoesExtras[i]))
            {
                lista.Add(triggersAnimacoesExtras[i]);
            }
        }

        return lista;
    }

    private int SortearIndiceExtra(int quantidade)
    {
        if (quantidade <= 1) return 0;

        int sorteado = Random.Range(0, quantidade);
        if (evitarRepetirExtraSeguido && sorteado == ultimoIndiceExtra)
        {
            sorteado = (sorteado + Random.Range(1, quantidade)) % quantidade;
        }

        return sorteado;
    }

    private void PararRotinaExtras()
    {
        if (rotinaExtras != null)
        {
            StopCoroutine(rotinaExtras);
            rotinaExtras = null;
        }
    }

    [ContextMenu("Testar Animacao Extra Agora")]
    private void ContextTestarExtra()
    {
        if (!Application.isPlaying) return;
        DispararAnimacaoExtraAgora();
    }

    [ContextMenu("Testar Voo Agora")]
    private void ContextTestarVoo()
    {
        if (!Application.isPlaying) return;
        IniciarSequenciaVoo();
    }

    private void DesenharGizmosTrajetoria()
    {
        Vector3 posInicio = transform.position;
        Vector3 posAbertura = pontoAberturaPlanador != null
            ? pontoAberturaPlanador.position
            : posInicio + transform.forward * 4f + Vector3.up * 2.2f;
        Vector3 posDestino = pontoDestinoVoo != null
            ? pontoDestinoVoo.position
            : posAbertura + transform.forward * 35f + Vector3.down * 3f;

        Gizmos.color = new Color(1f, 0.7f, 0.15f, 0.9f);
        Vector3 anterior = posInicio;
        int segmentos = 16;
        for (int i = 1; i <= segmentos; i++)
        {
            float t = i / (float)segmentos;
            float suave = Mathf.SmoothStep(0f, 1f, t);
            Vector3 ponto = Vector3.Lerp(posInicio, posAbertura, suave);
            ponto.y += Mathf.Sin(t * Mathf.PI) * alturaArcoPulo;
            Gizmos.DrawLine(anterior, ponto);
            anterior = ponto;
        }

        Gizmos.DrawWireSphere(posAbertura, 0.45f);

        Gizmos.color = Color.cyan;
        Gizmos.DrawLine(posAbertura, posDestino);
        Gizmos.DrawWireSphere(posDestino, 0.7f);

        Vector3 pontoFade = Vector3.Lerp(posAbertura, posDestino, progressoVooParaIniciarFade);
        Gizmos.color = Color.magenta;
        Gizmos.DrawWireSphere(pontoFade, 0.55f);
    }

    private void OnDrawGizmos()
    {
        if (!mostrarGizmos || !mostrarGizmosSempre) return;
        DesenharGizmosTrajetoria();
    }

    private void OnDrawGizmosSelected()
    {
        if (!mostrarGizmos || mostrarGizmosSempre) return;
        DesenharGizmosTrajetoria();
    }
}