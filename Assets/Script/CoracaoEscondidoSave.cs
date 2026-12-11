using UnityEngine;
using UnityEngine.Events;

[RequireComponent(typeof(Collider))]
public class CoracaoEscondidoSave : MonoBehaviour
{
    [Header("Identificacao no Save")]
    [SerializeField] private string idCoracaoSave = "Coracao_Escondido";
    [SerializeField] private bool coletarPorTrigger = true;
    [SerializeField] private bool desativarObjetoAoColetar = true;

    [Header("Integracao com Vida (PlayerStatus)")]
    [SerializeField] private bool concederPedacoNoPlayerStatus = true;
    [SerializeField] private PlayerStatus playerStatusAlvo;

    [Header("Feedback Opcional")]
    [SerializeField] private AudioSource audioSource;
    [SerializeField] private AudioClip somColetar;
    [SerializeField] private GameObject vfxColeta;
    [SerializeField] private UnityEvent aoColetarCoracaoEscondido;

    [Header("Gizmo")]
    [SerializeField] private bool mostrarGizmo = true;
    [SerializeField] private Color corGizmo = new Color(1f, 0.8f, 0.15f, 0.35f);

    private bool coletado;
    private ColetavelMeioCoracao coletavelNoMesmoObjeto;

    private void Awake()
    {
        coletavelNoMesmoObjeto = GetComponent<ColetavelMeioCoracao>();

        Collider col = GetComponent<Collider>();
        if (col != null)
        {
            col.isTrigger = true;
        }
    }

    private void Start()
    {
        if (RespawnCheckpointManager.Instance != null &&
            RespawnCheckpointManager.Instance.SaveHabilitado &&
            SaveSystemLEGO.CoracaoJaColetado(idCoracaoSave))
        {
            coletado = true;
            gameObject.SetActive(false);
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (!coletarPorTrigger || coletado) return;
        if (coletavelNoMesmoObjeto != null && coletavelNoMesmoObjeto.enabled) return;
        if (!EhJogadorControlado(other)) return;

        RegistrarColeta(other);
    }

    public void RegistrarColeta()
    {
        RegistrarColeta(null);
    }

    public void RegistrarColeta(Collider coletor)
    {
        if (coletado) return;
        coletado = true;

        SalvarColetaNoDisco();

        if (concederPedacoNoPlayerStatus)
        {
            AplicarPedacoDeCoracao(coletor);
        }

        if (vfxColeta != null)
        {
            Instantiate(vfxColeta, transform.position, Quaternion.identity);
        }

        if (audioSource != null && somColetar != null)
        {
            audioSource.PlayOneShot(somColetar);
        }

        aoColetarCoracaoEscondido?.Invoke();

        if (desativarObjetoAoColetar && (coletavelNoMesmoObjeto == null || !coletavelNoMesmoObjeto.enabled))
        {
            gameObject.SetActive(false);
        }
    }

    public void RegistrarColetaApenasSave()
    {
        if (coletado) return;
        coletado = true;

        SalvarColetaNoDisco();

        if (RespawnCheckpointManager.Instance != null && RespawnCheckpointManager.Instance.SaveHabilitado)
        {
            PlayerStatus.SincronizarTodosComSaveAtivo(false);
        }

        aoColetarCoracaoEscondido?.Invoke();
    }

    private void SalvarColetaNoDisco()
    {
        if (RespawnCheckpointManager.Instance != null)
        {
            RespawnCheckpointManager.Instance.RegistrarCoracaoColetado(idCoracaoSave);
        }
        else
        {
            SaveSystemLEGO.RegistrarCoracaoColetado(idCoracaoSave);
        }
    }

    private void AplicarPedacoDeCoracao(Collider coletor)
    {
        if (RespawnCheckpointManager.Instance != null && RespawnCheckpointManager.Instance.SaveHabilitado)
        {
            PlayerStatus.SincronizarTodosComSaveAtivo(false);
            return;
        }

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

    private bool EhJogadorControlado(Collider other)
    {
        IdentidadePersonagem id = other.GetComponentInParent<IdentidadePersonagem>();
        if (id != null)
        {
            return id.isPlayerControlled;
        }

        return other.CompareTag("Player");
    }

    private void OnDrawGizmosSelected()
    {
        if (!mostrarGizmo) return;

        Collider col = GetComponent<Collider>();
        if (col == null) return;

        Gizmos.matrix = transform.localToWorldMatrix;
        Gizmos.color = corGizmo;

        if (col is BoxCollider box)
        {
            Gizmos.DrawCube(box.center, box.size);
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireCube(box.center, box.size);
        }
        else if (col is SphereCollider sphere)
        {
            Gizmos.DrawSphere(sphere.center, sphere.radius);
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireSphere(sphere.center, sphere.radius);
        }

        Gizmos.matrix = Matrix4x4.identity;
    }
}