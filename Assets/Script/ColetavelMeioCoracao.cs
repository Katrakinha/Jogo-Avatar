using System.Collections;
using UnityEngine;
using UnityEngine.Events;

[RequireComponent(typeof(Collider))]
public class ColetavelMeioCoracao : MonoBehaviour
{
    [Header("Estado Inicial")]
    [SerializeField] private bool iniciarEscondido = true;
    [SerializeField] private GameObject visualMeioCoracao;
    [SerializeField] private bool desativarColisoresDoVisualInstanciado = true;

    [Header("Ajuste de Escala (Ao Vivo no Play)")]
    [SerializeField] private bool usarBaseOriginalDoPrefab = true;
    [SerializeField, Min(0.001f)] private float escalaGeral = 1f;
    [SerializeField, Range(0.1f, 3f)] private float ajusteEixoX = 1f;
    [SerializeField, Range(0.1f, 3f)] private float ajusteEixoY = 1f;
    [SerializeField, Range(0.1f, 3f)] private float ajusteEixoZ = 1f;

    [Header("Integracao com Vida (AvatarStatusData)")]
    [SerializeField] private bool concederPedacoNoPlayerStatus = true;
    [SerializeField] private PlayerStatus playerStatusAlvo;

    [Header("Animacao de Aparicao e Flutuacao")]
    [SerializeField] private float alturaSubidaInicial = 1.6f;
    [SerializeField] private float duracaoSubida = 0.7f;
    [SerializeField] private float velocidadeRotacao = 95f;
    [SerializeField] private float amplitudeFlutuacao = 0.16f;
    [SerializeField] private float velocidadeFlutuacao = 2.6f;

    [Header("Feedback de Coleta")]
    [SerializeField] private AudioSource audioSource;
    [SerializeField] private AudioClip somRevelar;
    [SerializeField] private AudioClip somColetar;
    [SerializeField] private GameObject vfxColeta;
    [SerializeField] private UnityEvent aoColetar;

    [Header("Gizmos")]
    [SerializeField] private bool mostrarGizmos = true;

    private Collider colisor;
    private GameObject visualInstancia;
    private CilindroTutorialController cilindroDono;
    private Coroutine rotinaRevelar;
    private Vector3 posicaoFinal;
    private Vector3 escalaOriginal;
    private bool disponivelParaColeta;
    private bool jaColetado;
    private bool inicializado;

    private void Awake()
    {
        Inicializar();

        if (iniciarEscondido)
        {
            EsconderImediato();
        }
        else
        {
            disponivelParaColeta = true;
            AplicarEscalaAtual();
        }
    }

    private void OnValidate()
    {
        escalaGeral = Mathf.Max(0.001f, escalaGeral);

        if (Application.isPlaying && disponivelParaColeta && !jaColetado)
        {
            AplicarEscalaAtual();
        }
    }

    private void Inicializar()
    {
        if (inicializado) return;

        colisor = GetComponent<Collider>();
        if (colisor != null)
        {
            colisor.isTrigger = true;
        }

        if (visualMeioCoracao != null)
        {
            if (!visualMeioCoracao.scene.IsValid())
            {
                visualInstancia = Instantiate(visualMeioCoracao, transform, false);
                visualInstancia.name = visualMeioCoracao.name + "_Instancia";
                visualInstancia.transform.localPosition = Vector3.zero;

                if (desativarColisoresDoVisualInstanciado)
                {
                    Collider[] colsVisuais = visualInstancia.GetComponentsInChildren<Collider>(true);
                    for (int i = 0; i < colsVisuais.Length; i++)
                    {
                        colsVisuais[i].enabled = false;
                    }
                }
            }
            else
            {
                visualInstancia = visualMeioCoracao;
            }
        }
        else
        {
            visualInstancia = gameObject;
        }

        posicaoFinal = transform.position;
        escalaOriginal = visualInstancia.transform.localScale;
        if (escalaOriginal.sqrMagnitude < 0.0001f)
        {
            escalaOriginal = Vector3.one;
        }

        inicializado = true;
    }

    private void Update()
    {
        if (!disponivelParaColeta || jaColetado || visualInstancia == null) return;

        AplicarEscalaAtual();

        float deslocamentoY = Mathf.Sin(Time.time * velocidadeFlutuacao) * amplitudeFlutuacao;
        transform.position = posicaoFinal + Vector3.up * deslocamentoY;
        visualInstancia.transform.Rotate(Vector3.up, velocidadeRotacao * Time.deltaTime, Space.World);
    }

    private Vector3 ObterEscalaFinal()
    {
        Vector3 baseEscala = usarBaseOriginalDoPrefab ? escalaOriginal : Vector3.one;
        float geral = Mathf.Max(0.001f, escalaGeral);

        return new Vector3(
            baseEscala.x * geral * ajusteEixoX,
            baseEscala.y * geral * ajusteEixoY,
            baseEscala.z * geral * ajusteEixoZ
        );
    }

    private void AplicarEscalaAtual()
    {
        if (visualInstancia == null) return;
        visualInstancia.transform.localScale = ObterEscalaFinal();
    }

    public void EsconderImediato()
    {
        Inicializar();
        disponivelParaColeta = false;

        if (rotinaRevelar != null)
        {
            StopCoroutine(rotinaRevelar);
            rotinaRevelar = null;
        }

        if (colisor != null)
        {
            colisor.enabled = false;
        }

        if (visualInstancia != null)
        {
            if (visualInstancia != gameObject)
            {
                visualInstancia.SetActive(false);
            }
            else
            {
                visualInstancia.transform.localScale = Vector3.zero;
            }
        }
    }

    public void RevelarParaColeta(CilindroTutorialController cilindro)
    {
        Inicializar();
        cilindroDono = cilindro;

        if (jaColetado) return;

        gameObject.SetActive(true);
        if (visualInstancia != null && visualInstancia != gameObject)
        {
            visualInstancia.SetActive(true);
        }

        if (rotinaRevelar != null)
        {
            StopCoroutine(rotinaRevelar);
        }

        rotinaRevelar = StartCoroutine(RotinaRevelar());
    }

    private IEnumerator RotinaRevelar()
    {
        if (audioSource != null && somRevelar != null)
        {
            audioSource.PlayOneShot(somRevelar);
        }

        Vector3 posInicio = posicaoFinal + Vector3.down * alturaSubidaInicial;
        transform.position = posInicio;

        if (visualInstancia != null)
        {
            visualInstancia.transform.localScale = Vector3.zero;
        }

        float tempo = 0f;
        while (tempo < duracaoSubida)
        {
            tempo += Time.deltaTime;
            float t = Mathf.Clamp01(tempo / Mathf.Max(0.01f, duracaoSubida));
            float suave = Mathf.SmoothStep(0f, 1f, t);

            transform.position = Vector3.Lerp(posInicio, posicaoFinal, suave);

            if (visualInstancia != null)
            {
                visualInstancia.transform.localScale = Vector3.Lerp(Vector3.zero, ObterEscalaFinal(), suave);
                visualInstancia.transform.Rotate(Vector3.up, velocidadeRotacao * 2f * Time.deltaTime, Space.World);
            }

            yield return null;
        }

        transform.position = posicaoFinal;
        AplicarEscalaAtual();

        if (colisor != null)
        {
            colisor.enabled = true;
        }

        disponivelParaColeta = true;
        rotinaRevelar = null;
    }

    private void OnTriggerEnter(Collider other)
    {
        if (!disponivelParaColeta || jaColetado) return;

        IdentidadePersonagem id = other.GetComponentInParent<IdentidadePersonagem>();
        bool ehPlayer = id != null ? id.isPlayerControlled : other.CompareTag("Player");
        if (!ehPlayer) return;

        Coletar(other);
    }

    private void Coletar(Collider coletor)
    {
        jaColetado = true;
        disponivelParaColeta = false;

        if (colisor != null)
        {
            colisor.enabled = false;
        }

        if (concederPedacoNoPlayerStatus)
        {
            PlayerStatus status = playerStatusAlvo;
            if (status == null && coletor != null)
            {
                status = coletor.GetComponentInParent<PlayerStatus>();
            }
            if (status == null)
            {
                status = FindFirstObjectByType<PlayerStatus>();
            }

            if (status != null)
            {
                status.ColetarPedacoDeCoracao();
            }
        }

        if (vfxColeta != null)
        {
            Instantiate(vfxColeta, transform.position, Quaternion.identity);
        }

        if (audioSource != null && somColetar != null)
        {
            audioSource.PlayOneShot(somColetar);
        }

        if (visualInstancia != null)
        {
            if (visualInstancia != gameObject)
            {
                visualInstancia.SetActive(false);
            }
            else
            {
                visualInstancia.transform.localScale = Vector3.zero;
            }
        }

        aoColetar?.Invoke();

        if (cilindroDono != null)
        {
            cilindroDono.NotificarRecompensaColetada();
        }
    }

    [ContextMenu("Testar Revelar Agora")]
    private void ContextTestarRevelar()
    {
        if (!Application.isPlaying) return;

        jaColetado = false;
        EsconderImediato();
        RevelarParaColeta(cilindroDono);
    }

    private void OnDrawGizmosSelected()
    {
        if (!mostrarGizmos) return;

        Gizmos.color = new Color(1f, 0.25f, 0.45f, 0.85f);
        Gizmos.DrawWireSphere(transform.position, 0.5f);

        Vector3 origemSubida = transform.position + Vector3.down * alturaSubidaInicial;
        Gizmos.color = new Color(1f, 0.6f, 0.2f, 0.65f);
        Gizmos.DrawLine(origemSubida, transform.position);
        Gizmos.DrawWireSphere(origemSubida, 0.2f);
    }
}