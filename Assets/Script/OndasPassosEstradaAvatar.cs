using UnityEngine;

public class OndasPassosEstradaAvatar : MonoBehaviour
{
    private const int MaxOndas = 12;

    private static readonly int IdTempoOndas = Shader.PropertyToID("_TempoOndasEstrada");
    private static readonly int IdPosTempoOndas = Shader.PropertyToID("_OndasEstradaPosTempo");
    private static readonly int IdForcaOndas = Shader.PropertyToID("_OndasEstradaForca");

    private static readonly Vector4[] PosicoesTempos = new Vector4[MaxOndas];
    private static readonly float[] Forcas = new float[MaxOndas];
    private static int proximoIndice;
    private static int ultimoFrameAtualizado = -1;
    private static int instanciasAtivas;
    private static bool dadosAlterados = true;

    [Header("Referencias")]
    [SerializeField] private PlayerMovement movimento;
    [SerializeField] private Transform pontoPeCustomizado;

    [Header("Passos Caminhando / Correndo")]
    [SerializeField] private bool emitirPassosAutomaticos = true;
    [SerializeField] private float distanciaEntrePassos = 1.25f;
    [SerializeField] private float velocidadeMinimaPasso = 0.35f;
    [SerializeField] private float deslocamentoLateralPe = 0.22f;
    [SerializeField] private float forcaPasso = 0.68f;

    [Header("Pulo, Queda e Air Scooter")]
    [SerializeField] private bool emitirNoPulo = true;
    [SerializeField] private float forcaPulo = 1.15f;
    [SerializeField] private bool emitirNaAterrissagem = true;
    [SerializeField] private float tempoMinimoNoArParaQueda = 0.14f;
    [SerializeField] private float forcaAterrissagemBase = 1.25f;
    [SerializeField] private float forcaAterrissagemMaxima = 1.75f;
    [SerializeField] private bool emitirNoAirScooter = true;
    [SerializeField] private float distanciaEntreOndasScooter = 0.9f;
    [SerializeField] private float forcaAirScooter = 0.8f;

    [Header("Filtros")]
    [SerializeField] private bool emitirDuranteCutscene = true;
    [SerializeField] private float intervaloMinimoEmissao = 0.08f;

    [Header("Gizmos")]
    [SerializeField] private bool mostrarGizmos = true;
    [SerializeField] private float raioPreviewOnda = 2.6f;

    private Vector3 ultimaPosicao;
    private float distanciaAcumulada;
    private float tempoNoAr;
    private float ultimoInstanteEmissao = -10f;
    private bool estavaNoChao = true;
    private bool peEsquerdoProximo = true;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetarEstaticos()
    {
        LimparBufferGlobal();
        instanciasAtivas = 0;
        ultimoFrameAtualizado = -1;
    }

    private static void LimparBufferGlobal()
    {
        for (int i = 0; i < MaxOndas; i++)
        {
            PosicoesTempos[i] = Vector4.zero;
            Forcas[i] = 0f;
        }

        proximoIndice = 0;
        dadosAlterados = true;
        EnviarParaShader();
    }

    private static void RegistrarOndaGlobal(Vector3 posicao, float forca)
    {
        PosicoesTempos[proximoIndice] = new Vector4(posicao.x, posicao.y, posicao.z, Time.time);
        Forcas[proximoIndice] = Mathf.Clamp(forca, 0.1f, 2.5f);
        proximoIndice = (proximoIndice + 1) % MaxOndas;
        dadosAlterados = true;
        EnviarParaShader();
    }

    private static void EnviarParaShader()
    {
        Shader.SetGlobalFloat(IdTempoOndas, Time.time);
        Shader.SetGlobalVectorArray(IdPosTempoOndas, PosicoesTempos);
        Shader.SetGlobalFloatArray(IdForcaOndas, Forcas);
        dadosAlterados = false;
    }

    private void Awake()
    {
        if (movimento == null)
        {
            movimento = GetComponent<PlayerMovement>();
        }
    }

    private void OnEnable()
    {
        if (instanciasAtivas == 0)
        {
            LimparBufferGlobal();
        }

        instanciasAtivas++;
        ultimaPosicao = transform.position;
        estavaNoChao = movimento == null || movimento.isGrounded;
        tempoNoAr = 0f;
        distanciaAcumulada = 0f;
    }

    private void OnDisable()
    {
        instanciasAtivas = Mathf.Max(0, instanciasAtivas - 1);
        if (instanciasAtivas == 0)
        {
            LimparBufferGlobal();
        }
    }

    private void LateUpdate()
    {
        if (ultimoFrameAtualizado != Time.frameCount)
        {
            ultimoFrameAtualizado = Time.frameCount;
            Shader.SetGlobalFloat(IdTempoOndas, Time.time);

            if (dadosAlterados)
            {
                EnviarParaShader();
            }
        }

        if (movimento == null)
        {
            ultimaPosicao = transform.position;
            return;
        }

        bool emCutscene = GameplayLockManager.Instance != null && GameplayLockManager.Instance.EmCutscene;
        if (emCutscene && !emitirDuranteCutscene)
        {
            ultimaPosicao = transform.position;
            estavaNoChao = movimento.isGrounded;
            tempoNoAr = 0f;
            distanciaAcumulada = 0f;
            return;
        }

        bool noChaoAgora = movimento.isGrounded;

        if (!noChaoAgora)
        {
            tempoNoAr += Time.deltaTime;
        }

        if (emitirNoPulo && (movimento.didJump || (estavaNoChao && !noChaoAgora)))
        {
            EmitirOndaComCooldown(ObterPosicaoPe(0f), forcaPulo, true);
            distanciaAcumulada = 0f;
        }
        else if (emitirNaAterrissagem && !estavaNoChao && noChaoAgora && tempoNoAr >= tempoMinimoNoArParaQueda)
        {
            float bonusQueda = Mathf.Clamp01((tempoNoAr - tempoMinimoNoArParaQueda) / 0.85f);
            float forcaQueda = Mathf.Lerp(forcaAterrissagemBase, forcaAterrissagemMaxima, bonusQueda);
            EmitirOndaComCooldown(ObterPosicaoPe(0f), forcaQueda, true);
            distanciaAcumulada = 0f;
        }

        if (noChaoAgora)
        {
            tempoNoAr = 0f;

            Vector3 delta = transform.position - ultimaPosicao;
            delta.y = 0f;
            float distPlana = delta.magnitude;
            float velPlana = Time.deltaTime > 0.0001f ? distPlana / Time.deltaTime : 0f;

            if (movimento.isAirScooter)
            {
                if (emitirNoAirScooter && velPlana >= velocidadeMinimaPasso)
                {
                    distanciaAcumulada += distPlana;
                    if (distanciaAcumulada >= distanciaEntreOndasScooter)
                    {
                        distanciaAcumulada = 0f;
                        EmitirOndaComCooldown(ObterPosicaoPe(0f), forcaAirScooter, false);
                    }
                }
            }
            else if (emitirPassosAutomaticos && velPlana >= velocidadeMinimaPasso)
            {
                distanciaAcumulada += distPlana;
                if (distanciaAcumulada >= distanciaEntrePassos)
                {
                    distanciaAcumulada = 0f;
                    float lado = peEsquerdoProximo ? -deslocamentoLateralPe : deslocamentoLateralPe;
                    peEsquerdoProximo = !peEsquerdoProximo;
                    EmitirOndaComCooldown(ObterPosicaoPe(lado), forcaPasso, false);
                }
            }
            else
            {
                distanciaAcumulada = Mathf.Min(distanciaAcumulada, distanciaEntrePassos * 0.65f);
            }
        }

        estavaNoChao = noChaoAgora;
        ultimaPosicao = transform.position;
    }

    public void AnimEvent_PassoEsquerdo()
    {
        EmitirOndaComCooldown(ObterPosicaoPe(-deslocamentoLateralPe), forcaPasso, false);
    }

    public void AnimEvent_PassoDireito()
    {
        EmitirOndaComCooldown(ObterPosicaoPe(deslocamentoLateralPe), forcaPasso, false);
    }

    public void EmitirOndaManual(float forca)
    {
        EmitirOndaComCooldown(ObterPosicaoPe(0f), forca, true);
    }

    private void EmitirOndaComCooldown(Vector3 pos, float forca, bool ignorarCooldown)
    {
        if (!ignorarCooldown && (Time.time - ultimoInstanteEmissao) < intervaloMinimoEmissao)
        {
            return;
        }

        ultimoInstanteEmissao = Time.time;
        RegistrarOndaGlobal(pos, forca);
    }

    private Vector3 ObterPosicaoPe(float deslocamentoLateral)
    {
        Vector3 basePe;

        if (pontoPeCustomizado != null)
        {
            basePe = pontoPeCustomizado.position;
        }
        else if (movimento != null && movimento.groundCheck != null)
        {
            basePe = movimento.groundCheck.position;
        }
        else
        {
            basePe = transform.position;
        }

        return basePe + transform.right * deslocamentoLateral;
    }

    private void OnDrawGizmosSelected()
    {
        if (!mostrarGizmos) return;

        Vector3 centroPe = ObterPosicaoPe(0f);
        Vector3 peEsq = ObterPosicaoPe(-deslocamentoLateralPe);
        Vector3 peDir = ObterPosicaoPe(deslocamentoLateralPe);

        Gizmos.color = new Color(0.35f, 0.95f, 1f, 0.85f);
        Gizmos.DrawWireSphere(peEsq, 0.09f);
        Gizmos.DrawWireSphere(peDir, 0.09f);

        Gizmos.color = new Color(0.75f, 0.45f, 1f, 0.6f);
        int segmentos = 28;
        Vector3 pontoAnterior = centroPe + new Vector3(raioPreviewOnda, 0.03f, 0f);

        for (int i = 1; i <= segmentos; i++)
        {
            float angulo = (i / (float)segmentos) * Mathf.PI * 2f;
            Vector3 pontoAtual = centroPe + new Vector3(Mathf.Cos(angulo) * raioPreviewOnda, 0.03f, Mathf.Sin(angulo) * raioPreviewOnda);
            Gizmos.DrawLine(pontoAnterior, pontoAtual);
            pontoAnterior = pontoAtual;
        }
    }
}