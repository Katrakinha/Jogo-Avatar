using UnityEngine;
using UnityEngine.Events;

[RequireComponent(typeof(Collider))]
public class CoracaoEscondidoSave : MonoBehaviour
{
    [Header("Identificacao no Save")]
    [SerializeField] private string idCoracaoSave = "Coracao_Escondido";
    [SerializeField] private bool coletarPorTrigger = true;
    [SerializeField] private bool desativarObjetoAoColetar = true;

    [Header("Feedback Opcional")]
    [SerializeField] private UnityEvent aoColetarCoracaoEscondido;

    [Header("Gizmo")]
    [SerializeField] private bool mostrarGizmo = true;
    [SerializeField] private Color corGizmo = new Color(1f, 0.8f, 0.15f, 0.35f);

    private bool coletado;

    private void Awake()
    {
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
        if (!EhJogadorControlado(other)) return;

        RegistrarColeta();
    }

    public void RegistrarColeta()
    {
        if (coletado) return;
        coletado = true;

        if (RespawnCheckpointManager.Instance != null)
        {
            RespawnCheckpointManager.Instance.RegistrarCoracaoColetado(idCoracaoSave);
        }
        else
        {
            SaveSystemLEGO.RegistrarCoracaoColetado(idCoracaoSave);
        }

        aoColetarCoracaoEscondido?.Invoke();

        if (desativarObjetoAoColetar)
        {
            gameObject.SetActive(false);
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