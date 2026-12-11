using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public enum ModoCorArcoLego
{
    GradientePorPosicaoDaPeca,
    GradienteGlobalPeloProgresso
}

public class ArcoCarregamentoLegoUI : MonoBehaviour
{
    [Header("Alvo e Visual")]
    [SerializeField] private Transform alvoParaSeguir;
    [SerializeField] private GameObject objetoVisualArco;
    [SerializeField] private Vector3 offsetAcimaAlvo = new Vector3(0f, 2.6f, 0f);
    [SerializeField] private bool desacoplarNaCena = true;
    [SerializeField] private bool olharParaCamera = true;
    [SerializeField] private bool travarBillboardNoEixoY = false;
    [SerializeField] private Vector3 rotacaoAjusteFrente = Vector3.zero;

    [Header("Pecas do Arco (Ordem Esquerda -> Direita)")]
    [SerializeField] private Transform containerPecasParaAutoPreencher;
    [SerializeField] private List<Transform> pecasEmOrdem = new List<Transform>();
    [SerializeField] private bool inverterOrdemLevantamento = false;

    [Header("Animacao Deitada -> Em Pe")]
    [SerializeField] private bool usarDobradicaAutomaticaNoArco = true;
    [SerializeField, Range(-180f, 180f)] private float anguloDeitadoGraus = 90f;
    [SerializeField] private Vector3 anguloDeitadoLocal = new Vector3(-90f, 0f, 0f);
    [SerializeField] private bool rotacionarNoEspacoLocalDaPeca = true;
    [SerializeField, Range(0f, 0.85f)] private float sobreposicaoEntrePecas = 0.35f;
    [SerializeField] private AnimationCurve curvaLevantamento = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);
    [SerializeField, Range(0f, 1f)] private float escalaQuandoDeitada = 1f;

    [Header("Cores das Pecas Brancas (Vermelho -> Amarelo -> Verde)")]
    [SerializeField] private bool habilitarCoresNasPecasBrancas = true;
    [SerializeField] private ModoCorArcoLego modoCor = ModoCorArcoLego.GradientePorPosicaoDaPeca;
    [SerializeField] private List<Renderer> renderersPecasBrancas = new List<Renderer>();
    [SerializeField] private string filtroNomePecaBranca = "98138";
    [SerializeField] private Color corInicio = new Color(1f, 0.15f, 0.15f, 1f);
    [SerializeField] private Color corMeio = new Color(1f, 0.88f, 0.12f, 1f);
    [SerializeField] private Color corFinal = new Color(0.18f, 0.95f, 0.28f, 1f);
    [SerializeField, Range(0.1f, 0.9f)] private float pontoCorMeio = 0.5f;
    [SerializeField] private bool misturarComCorQuandoDeitada = true;
    [SerializeField] private Color corQuandoDeitada = Color.white;
    [SerializeField] private bool aplicarEmissaoNaCor = false;
    [SerializeField, Min(0f)] private float intensidadeEmissao = 1.5f;

    [Header("Encerramento ao Confirmar")]
    [SerializeField, Min(0f)] private float tempoVisivelAposConfirmar = 0.18f;
    [SerializeField, Min(1f)] private float escalaPopConfirmacao = 1.12f;

    [Header("Preview no Play e Gizmos")]
    [SerializeField] private bool previewManualNoPlay = false;
    [SerializeField, Range(0f, 1f)] private float progressoPreview = 0f;
    [SerializeField] private bool mostrarGizmos = true;
    [SerializeField, Min(0.02f)] private float tamanhoGizmoDobradica = 0.2f;

    private static readonly int PropBaseColor = Shader.PropertyToID("_BaseColor");
    private static readonly int PropColor = Shader.PropertyToID("_Color");
    private static readonly int PropEmissionColor = Shader.PropertyToID("_EmissionColor");

    private Quaternion[] rotacoesOriginaisEmPe;
    private Vector3[] escalasOriginais;
    private Vector3[] eixosDobradicaNoPai;
    private MaterialPropertyBlock propBlock;
    private Vector3 escalaBaseVisual;
    private bool inicializado;
    private bool carregandoAtivo;
    private bool previewEstavaAtivo;
    private float progressoAtual;
    private Coroutine rotinaConfirmacao;

    private GameObject AlvoVisual => objetoVisualArco != null ? objetoVisualArco : gameObject;

    private void Awake()
    {
        GarantirInicializado();
    }

    private void Start()
    {
        if (!carregandoAtivo && !previewManualNoPlay)
        {
            AlvoVisual.SetActive(false);
        }
    }

    private void LateUpdate()
    {
        if (previewManualNoPlay)
        {
            if (!previewEstavaAtivo)
            {
                previewEstavaAtivo = true;
                AlvoVisual.transform.localScale = escalaBaseVisual;
                AlvoVisual.SetActive(true);
            }

            AtualizarPosicaoEBillboard();
            AplicarProgressoNasPecas(progressoPreview);
            return;
        }

        if (previewEstavaAtivo)
        {
            previewEstavaAtivo = false;
            if (!carregandoAtivo && rotinaConfirmacao == null)
            {
                AlvoVisual.SetActive(false);
            }
        }

        if (!carregandoAtivo && rotinaConfirmacao == null) return;

        AtualizarPosicaoEBillboard();
    }

    public void IniciarCarregamento(Transform novoAlvo = null)
    {
        if (novoAlvo != null)
        {
            alvoParaSeguir = novoAlvo;
        }

        if (!gameObject.activeSelf)
        {
            gameObject.SetActive(true);
        }

        GarantirInicializado();

        if (rotinaConfirmacao != null)
        {
            StopCoroutine(rotinaConfirmacao);
            rotinaConfirmacao = null;
        }

        carregandoAtivo = true;
        progressoAtual = 0f;

        AlvoVisual.transform.localScale = escalaBaseVisual;
        if (!AlvoVisual.activeSelf)
        {
            AlvoVisual.SetActive(true);
        }

        AtualizarPosicaoEBillboard();
        AplicarProgressoNasPecas(0f);
    }

    public void AtualizarProgresso(float progressoNormalizado)
    {
        if (!carregandoAtivo) return;

        progressoAtual = Mathf.Clamp01(progressoNormalizado);
        AplicarProgressoNasPecas(progressoAtual);
    }

    public void ConcluirCarregamento()
    {
        if (!carregandoAtivo && !AlvoVisual.activeSelf) return;

        carregandoAtivo = false;
        progressoAtual = 1f;
        AplicarProgressoNasPecas(1f);

        if (rotinaConfirmacao != null)
        {
            StopCoroutine(rotinaConfirmacao);
        }

        if (gameObject.activeInHierarchy && tempoVisivelAposConfirmar > 0f)
        {
            rotinaConfirmacao = StartCoroutine(RotinaPopEOcultar());
        }
        else
        {
            AlvoVisual.transform.localScale = escalaBaseVisual;
            AlvoVisual.SetActive(false);
        }
    }

    public void CancelarCarregamento()
    {
        carregandoAtivo = false;
        progressoAtual = 0f;

        if (rotinaConfirmacao != null)
        {
            StopCoroutine(rotinaConfirmacao);
            rotinaConfirmacao = null;
        }

        if (inicializado)
        {
            AlvoVisual.transform.localScale = escalaBaseVisual;
            AplicarProgressoNasPecas(0f);
        }

        if (AlvoVisual.activeSelf)
        {
            AlvoVisual.SetActive(false);
        }
    }

    private void GarantirInicializado()
    {
        if (inicializado) return;
        inicializado = true;

        if (propBlock == null)
        {
            propBlock = new MaterialPropertyBlock();
        }

        if (alvoParaSeguir == null && transform.parent != null)
        {
            alvoParaSeguir = transform.parent;
        }

        if (desacoplarNaCena && Application.isPlaying && transform.parent != null)
        {
            transform.SetParent(null, true);
        }

        escalaBaseVisual = AlvoVisual.transform.localScale;

        int total = pecasEmOrdem != null ? pecasEmOrdem.Count : 0;
        rotacoesOriginaisEmPe = new Quaternion[total];
        escalasOriginais = new Vector3[total];
        eixosDobradicaNoPai = new Vector3[total];

        for (int i = 0; i < total; i++)
        {
            Transform peca = pecasEmOrdem[i];
            if (peca == null) continue;

            rotacoesOriginaisEmPe[i] = peca.localRotation;
            escalasOriginais[i] = peca.localScale;

            Vector3 tangenteMundo = CalcularTangenteMundoDaPeca(i);
            Transform pai = peca.parent;
            Vector3 eixoNoPai = pai != null
                ? pai.InverseTransformDirection(tangenteMundo)
                : tangenteMundo;

            eixosDobradicaNoPai[i] = eixoNoPai.sqrMagnitude > 0.0001f
                ? eixoNoPai.normalized
                : Vector3.right;
        }

        if (habilitarCoresNasPecasBrancas && (renderersPecasBrancas == null || renderersPecasBrancas.Count == 0))
        {
            PreencherRenderersPecasBrancasAutomatico();
        }
    }

    private Vector3 CalcularTangenteMundoDaPeca(int indice)
    {
        if (pecasEmOrdem == null || pecasEmOrdem.Count < 2)
        {
            return transform.right;
        }

        int total = pecasEmOrdem.Count;
        Transform atual = pecasEmOrdem[indice];
        if (atual == null) return transform.right;

        Vector3 dir = Vector3.zero;

        if (indice == 0)
        {
            Transform prox = pecasEmOrdem[1];
            if (total >= 3 && prox != null && pecasEmOrdem[2] != null)
            {
                dir = (-3f * atual.position) + (4f * prox.position) - pecasEmOrdem[2].position;
            }
            else if (prox != null)
            {
                dir = prox.position - atual.position;
            }
        }
        else if (indice == total - 1)
        {
            Transform ant = pecasEmOrdem[total - 2];
            if (total >= 3 && ant != null && pecasEmOrdem[total - 3] != null)
            {
                dir = (3f * atual.position) - (4f * ant.position) + pecasEmOrdem[total - 3].position;
            }
            else if (ant != null)
            {
                dir = atual.position - ant.position;
            }
        }
        else
        {
            Transform ant = pecasEmOrdem[indice - 1];
            Transform prox = pecasEmOrdem[indice + 1];
            if (ant != null && prox != null)
            {
                dir = prox.position - ant.position;
            }
            else if (prox != null)
            {
                dir = prox.position - atual.position;
            }
            else if (ant != null)
            {
                dir = atual.position - ant.position;
            }
        }

        return dir.sqrMagnitude > 0.0001f ? dir.normalized : transform.right;
    }

    private void AtualizarPosicaoEBillboard()
    {
        if (alvoParaSeguir != null)
        {
            transform.position = alvoParaSeguir.position + offsetAcimaAlvo;
        }

        if (!olharParaCamera) return;

        Camera cam = Camera.main;
        if (cam == null) return;

        Vector3 dirParaCamera = cam.transform.position - transform.position;
        if (travarBillboardNoEixoY)
        {
            dirParaCamera.y = 0f;
            if (dirParaCamera.sqrMagnitude < 0.0001f) return;

            transform.rotation = Quaternion.LookRotation(dirParaCamera.normalized, Vector3.up) * Quaternion.Euler(rotacaoAjusteFrente);
        }
        else
        {
            if (dirParaCamera.sqrMagnitude < 0.0001f) return;

            transform.rotation = Quaternion.LookRotation(dirParaCamera.normalized, cam.transform.up) * Quaternion.Euler(rotacaoAjusteFrente);
        }
    }

    private void AplicarProgressoNasPecas(float progresso)
    {
        if (!inicializado || pecasEmOrdem == null || pecasEmOrdem.Count == 0) return;

        int total = pecasEmOrdem.Count;
        float sobreposicao = Mathf.Clamp(sobreposicaoEntrePecas, 0f, 0.85f);
        float janelaPeca = 1f / Mathf.Max(1f, total - (total - 1) * sobreposicao);
        Quaternion offsetDeitadoManual = Quaternion.Euler(anguloDeitadoLocal);

        for (int i = 0; i < total; i++)
        {
            Transform peca = pecasEmOrdem[i];
            if (peca == null || i >= rotacoesOriginaisEmPe.Length) continue;

            int ordem = inverterOrdemLevantamento ? (total - 1 - i) : i;
            float inicioPeca = ordem * janelaPeca * (1f - sobreposicao);
            float tLinear = Mathf.Clamp01((progresso - inicioPeca) / Mathf.Max(0.0001f, janelaPeca));
            float tCurva = curvaLevantamento != null ? curvaLevantamento.Evaluate(tLinear) : tLinear;

            Quaternion rotEmPe = rotacoesOriginaisEmPe[i];

            if (usarDobradicaAutomaticaNoArco && i < eixosDobradicaNoPai.Length && eixosDobradicaNoPai[i].sqrMagnitude > 0.0001f)
            {
                float anguloAtual = Mathf.LerpUnclamped(anguloDeitadoGraus, 0f, tCurva);
                peca.localRotation = Quaternion.AngleAxis(anguloAtual, eixosDobradicaNoPai[i]) * rotEmPe;
            }
            else
            {
                Quaternion rotDeitada = rotacionarNoEspacoLocalDaPeca
                    ? (rotEmPe * offsetDeitadoManual)
                    : (offsetDeitadoManual * rotEmPe);

                peca.localRotation = Quaternion.SlerpUnclamped(rotDeitada, rotEmPe, tCurva);
            }

            if (escalaQuandoDeitada < 0.999f)
            {
                float fatorEscala = Mathf.LerpUnclamped(escalaQuandoDeitada, 1f, tCurva);
                peca.localScale = escalasOriginais[i] * Mathf.Max(0f, fatorEscala);
            }
            else
            {
                peca.localScale = escalasOriginais[i];
            }

            if (habilitarCoresNasPecasBrancas && renderersPecasBrancas != null && i < renderersPecasBrancas.Count)
            {
                Renderer rend = renderersPecasBrancas[i];
                if (rend != null)
                {
                    float fracPosicao = total > 1 ? (float)ordem / (total - 1) : 1f;
                    float tCor = modoCor == ModoCorArcoLego.GradienteGlobalPeloProgresso
                        ? progresso
                        : fracPosicao;

                    Color corAlvo = AvaliarCorGradiente(tCor);
                    Color corFinalPeca = misturarComCorQuandoDeitada
                        ? Color.Lerp(corQuandoDeitada, corAlvo, tLinear)
                        : corAlvo;

                    AplicarCorNoRenderer(rend, corFinalPeca, tLinear);
                }
            }
        }
    }

    private Color AvaliarCorGradiente(float t)
    {
        t = Mathf.Clamp01(t);
        float meio = Mathf.Clamp(pontoCorMeio, 0.05f, 0.95f);

        if (t <= meio)
        {
            return Color.Lerp(corInicio, corMeio, t / meio);
        }

        return Color.Lerp(corMeio, corFinal, (t - meio) / (1f - meio));
    }

    private void AplicarCorNoRenderer(Renderer rend, Color cor, float intensidadeAtiva)
    {
        if (propBlock == null)
        {
            propBlock = new MaterialPropertyBlock();
        }

        rend.GetPropertyBlock(propBlock);
        propBlock.SetColor(PropBaseColor, cor);
        propBlock.SetColor(PropColor, cor);

        if (aplicarEmissaoNaCor)
        {
            float forca = misturarComCorQuandoDeitada ? (intensidadeEmissao * intensidadeAtiva) : intensidadeEmissao;
            propBlock.SetColor(PropEmissionColor, cor * forca);
        }

        rend.SetPropertyBlock(propBlock);
    }

    private void PreencherRenderersPecasBrancasAutomatico()
    {
        if (pecasEmOrdem == null || pecasEmOrdem.Count == 0) return;

        renderersPecasBrancas.Clear();

        for (int i = 0; i < pecasEmOrdem.Count; i++)
        {
            Transform conjunto = pecasEmOrdem[i];
            if (conjunto == null)
            {
                renderersPecasBrancas.Add(null);
                continue;
            }

            Renderer[] filhos = conjunto.GetComponentsInChildren<Renderer>(true);
            Renderer escolhido = null;

            if (!string.IsNullOrWhiteSpace(filtroNomePecaBranca))
            {
                for (int j = 0; j < filhos.Length; j++)
                {
                    if (filhos[j] != null && filhos[j].name.IndexOf(filtroNomePecaBranca, StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        escolhido = filhos[j];
                        break;
                    }
                }
            }

            if (escolhido == null)
            {
                for (int j = 0; j < filhos.Length; j++)
                {
                    if (filhos[j] == null || filhos[j].sharedMaterial == null) continue;
                    string matName = filhos[j].sharedMaterial.name;
                    if (matName.IndexOf("white", StringComparison.OrdinalIgnoreCase) >= 0 ||
                        matName.IndexOf("branc", StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        escolhido = filhos[j];
                        break;
                    }
                }
            }

            if (escolhido == null && filhos.Length > 0)
            {
                escolhido = filhos[filhos.Length - 1];
            }

            renderersPecasBrancas.Add(escolhido);
        }
    }

    private IEnumerator RotinaPopEOcultar()
    {
        Transform alvoEscala = AlvoVisual.transform;
        float metade = tempoVisivelAposConfirmar * 0.5f;
        float tempo = 0f;

        while (tempo < metade)
        {
            tempo += Time.deltaTime;
            float t = Mathf.Clamp01(tempo / Mathf.Max(0.001f, metade));
            alvoEscala.localScale = Vector3.Lerp(escalaBaseVisual, escalaBaseVisual * escalaPopConfirmacao, t);
            yield return null;
        }

        tempo = 0f;
        while (tempo < metade)
        {
            tempo += Time.deltaTime;
            float t = Mathf.Clamp01(tempo / Mathf.Max(0.001f, metade));
            alvoEscala.localScale = Vector3.Lerp(escalaBaseVisual * escalaPopConfirmacao, Vector3.zero, t);
            yield return null;
        }

        alvoEscala.localScale = escalaBaseVisual;
        rotinaConfirmacao = null;
        AlvoVisual.SetActive(false);
    }

    [ContextMenu("Preencher Pecas Pelos Filhos")]
    private void ContextPreencherPecasPelosFilhos()
    {
        Transform raiz = containerPecasParaAutoPreencher != null ? containerPecasParaAutoPreencher : transform;
        pecasEmOrdem.Clear();

        for (int i = 0; i < raiz.childCount; i++)
        {
            pecasEmOrdem.Add(raiz.GetChild(i));
        }
    }

    [ContextMenu("Auto-Encontrar Pecas Brancas Nos Conjuntos")]
    private void ContextAutoEncontrarPecasBrancas()
    {
        PreencherRenderersPecasBrancasAutomatico();
    }

    private void OnDrawGizmosSelected()
    {
        if (!mostrarGizmos) return;

        Transform refAlvo = alvoParaSeguir != null ? alvoParaSeguir : transform.parent;
        Vector3 centroArco = refAlvo != null ? (refAlvo.position + offsetAcimaAlvo) : transform.position;

        if (refAlvo != null)
        {
            Gizmos.color = new Color(0f, 0.85f, 1f, 0.6f);
            Gizmos.DrawLine(refAlvo.position, centroArco);
        }

        Gizmos.color = Color.cyan;
        Gizmos.DrawWireSphere(centroArco, 0.18f);

        Vector3 frenteComAjuste = (transform.rotation * Quaternion.Euler(rotacaoAjusteFrente)) * Vector3.forward;
        Gizmos.color = Color.blue;
        Gizmos.DrawRay(centroArco, frenteComAjuste * 0.85f);

        if (pecasEmOrdem == null) return;

        int total = pecasEmOrdem.Count;
        for (int i = 0; i < total; i++)
        {
            Transform peca = pecasEmOrdem[i];
            if (peca == null) continue;

            int ordem = inverterOrdemLevantamento ? (total - 1 - i) : i;
            float frac = total > 1 ? (float)ordem / (total - 1) : 1f;
            Gizmos.color = AvaliarCorGradiente(frac);
            Gizmos.DrawWireSphere(peca.position, 0.05f);

            if (i + 1 < total && pecasEmOrdem[i + 1] != null)
            {
                Gizmos.color = new Color(0.2f, 0.9f, 1f, 0.55f);
                Gizmos.DrawLine(peca.position, pecasEmOrdem[i + 1].position);
            }

            Vector3 eixoMundo;
            if (Application.isPlaying && inicializado && eixosDobradicaNoPai != null && i < eixosDobradicaNoPai.Length)
            {
                eixoMundo = peca.parent != null
                    ? peca.parent.TransformDirection(eixosDobradicaNoPai[i]).normalized
                    : eixosDobradicaNoPai[i].normalized;
            }
            else
            {
                eixoMundo = CalcularTangenteMundoDaPeca(i);
            }

            Gizmos.color = Color.magenta;
            Gizmos.DrawLine(
                peca.position - eixoMundo * tamanhoGizmoDobradica,
                peca.position + eixoMundo * tamanhoGizmoDobradica
            );
        }
    }
}