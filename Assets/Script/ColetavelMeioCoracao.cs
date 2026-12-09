using System.Collections;
using UnityEngine;
using UnityEngine.Events;

[RequireComponent(typeof(Collider))]
public class ColetavelMeioCoracao : MonoBehaviour
{
    [Header("Estado Inicial")]
    [SerializeField] private bool iniciarEscondido = true;
    [SerializeField] private GameObject visualMeioCoracao;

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
    private CilindroTutorialController cilindroDono;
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

        if (visualMeioCoracao == null)
        {
            visualMeioCoracao = gameObject;
        }

        posicaoFinal = transform.position;
        escalaOriginal = visualMeioCoracao.transform.localScale;
        inicializado = true;
    }

    private void Update()
    {
        if (!disponivelParaColeta || jaColetado) return;

        float deslocamentoY = Mathf.Sin(Time.time * velocidadeFlutuacao) * amplitudeFlutuacao;
        transform.position = posicaoFinal + Vector3.up * deslocamentoY;
        visualMeioCoracao.transform.Rotate(Vector3.up, velocidadeRotacao * Time.deltaTime, Space.World);
    }

    public void EsconderImediato()
    {
        Inicializar();
        disponivelParaColeta = false;

        if (colisor != null)
        {
            colisor.enabled = false;
        }

        if (visualMeioCoracao != gameObject)
        {
            visualMeioCoracao.SetActive(false);
        }
        else
        {
            visualMeioCoracao.transform.localScale = Vector3.zero;
        }
    }

    public void RevelarParaColeta(CilindroTutorialController cilindro)
    {
        Inicializar();
        cilindroDono = cilindro;

        if (jaColetado) return;

        gameObject.SetActive(true);
        if (visualMeioCoracao != gameObject)
        {
            visualMeioCoracao.SetActive(true);
        }

        StartCoroutine(RotinaRevelar());
    }

    private IEnumerator RotinaRevelar()
    {
        if (audioSource != null && somRevelar != null)
        {
            audioSource.PlayOneShot(somRevelar);
        }

        Vector3 posInicio = posicaoFinal + Vector3.down * alturaSubidaInicial;
        transform.position = posInicio;
        visualMeioCoracao.transform.localScale = Vector3.zero;

        float tempo = 0f;
        while (tempo < duracaoSubida)
        {
            tempo += Time.deltaTime;
            float t = Mathf.Clamp01(tempo / Mathf.Max(0.01f, duracaoSubida));
            float suave = Mathf.SmoothStep(0f, 1f, t);

            transform.position = Vector3.Lerp(posInicio, posicaoFinal, suave);
            visualMeioCoracao.transform.localScale = Vector3.Lerp(Vector3.zero, escalaOriginal, suave);
            visualMeioCoracao.transform.Rotate(Vector3.up, velocidadeRotacao * 2f * Time.deltaTime, Space.World);
            yield return null;
        }

        transform.position = posicaoFinal;
        visualMeioCoracao.transform.localScale = escalaOriginal;

        if (colisor != null)
        {
            colisor.enabled = true;
        }

        disponivelParaColeta = true;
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

        if (visualMeioCoracao != gameObject)
        {
            visualMeioCoracao.SetActive(false);
        }
        else
        {
            visualMeioCoracao.transform.localScale = Vector3.zero;
        }

        aoColetar?.Invoke();

        if (cilindroDono != null)
        {
            cilindroDono.NotificarRecompensaColetada();
        }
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