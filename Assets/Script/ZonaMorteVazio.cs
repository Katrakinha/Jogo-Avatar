using UnityEngine;

[RequireComponent(typeof(Collider))]
public class ZonaMorteVazio : MonoBehaviour
{
    [Header("Visualizacao")]
    [SerializeField] private bool mostrarGizmos = true;
    [SerializeField] private Color corGizmo = new Color(1f, 0.15f, 0.15f, 0.2f);

    private void Awake()
    {
        Collider col = GetComponent<Collider>();
        if (col != null)
        {
            col.isTrigger = true;
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (RespawnCheckpointManager.Instance == null) return;

        IdentidadePersonagem id = other.GetComponentInParent<IdentidadePersonagem>();
        if (id != null)
        {
            if (id.isPlayerControlled)
            {
                RespawnCheckpointManager.Instance.MorrerERespawnar(true);
            }
            else
            {
                RespawnCheckpointManager.Instance.TeleportarParceiroParaPertoDoPlayer(id);
            }
            return;
        }

        if (other.CompareTag("Player"))
        {
            RespawnCheckpointManager.Instance.MorrerERespawnar(true);
        }
    }

    private void OnDrawGizmos()
    {
        if (!mostrarGizmos) return;

        Collider col = GetComponent<Collider>();
        if (col == null) return;

        Gizmos.matrix = transform.localToWorldMatrix;
        Gizmos.color = corGizmo;

        if (col is BoxCollider box)
        {
            Gizmos.DrawCube(box.center, box.size);
            Gizmos.color = new Color(corGizmo.r, corGizmo.g, corGizmo.b, 0.9f);
            Gizmos.DrawWireCube(box.center, box.size);
        }
        else if (col is SphereCollider sphere)
        {
            Gizmos.DrawSphere(sphere.center, sphere.radius);
            Gizmos.color = new Color(corGizmo.r, corGizmo.g, corGizmo.b, 0.9f);
            Gizmos.DrawWireSphere(sphere.center, sphere.radius);
        }

        Gizmos.matrix = Matrix4x4.identity;
    }
}