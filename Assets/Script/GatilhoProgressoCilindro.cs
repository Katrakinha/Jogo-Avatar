using UnityEngine;

public class GatilhoProgressoCilindro : MonoBehaviour
{
    [Header("Alvo")]
    [SerializeField] private CilindroTutorialController cilindroAlvo;
    [SerializeField] private string idCondicaoManual = "Plataforma";
    [SerializeField] private float quantidadeProgresso = 1f;

    [Header("Configuracao de Trigger")]
    [SerializeField] private bool dispararAoEntrarNoTrigger = true;
    [SerializeField] private bool dispararApenasUmaVez = true;
    [SerializeField] private bool exigirPersonagemControlado = true;

    [Header("Gizmos")]
    [SerializeField] private bool mostrarGizmos = true;

    private bool jaDisparou;

    private void Awake()
    {
        if (dispararAoEntrarNoTrigger)
        {
            Collider col = GetComponent<Collider>();
            if (col != null)
            {
                col.isTrigger = true;
            }
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (!dispararAoEntrarNoTrigger) return;
        if (dispararApenasUmaVez && jaDisparou) return;

        if (exigirPersonagemControlado)
        {
            IdentidadePersonagem id = other.GetComponentInParent<IdentidadePersonagem>();
            bool ehPlayer = id != null ? id.isPlayerControlled : other.CompareTag("Player");
            if (!ehPlayer) return;
        }

        Disparar();
    }

    public void Disparar()
    {
        if (dispararApenasUmaVez && jaDisparou) return;
        if (cilindroAlvo == null) return;
        if (cilindroAlvo.EstadoAtual != EstadoCilindroTutorial.EmDesafio) return;

        jaDisparou = true;
        cilindroAlvo.RegistrarProgressoManual(idCondicaoManual, quantidadeProgresso);
    }

    private void OnDrawGizmosSelected()
    {
        if (!mostrarGizmos) return;

        Gizmos.color = new Color(0.25f, 1f, 0.45f, 0.85f);
        Gizmos.DrawWireSphere(transform.position, 0.35f);

        if (cilindroAlvo != null)
        {
            Gizmos.color = Color.yellow;
            Gizmos.DrawLine(transform.position, cilindroAlvo.transform.position);
        }
    }
}