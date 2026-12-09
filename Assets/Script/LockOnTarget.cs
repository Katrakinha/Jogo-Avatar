using UnityEngine;

public class LockOnTarget : MonoBehaviour
{
    [Header("Pontos de Âncora (Opcionais)")]
    [SerializeField] private Transform pontoDeMira;
    [SerializeField] private Transform pontoIndicador;

    [Header("Offsets Padrão")]
    [SerializeField] private Vector3 offsetMiraPadrao = new Vector3(0f, 1.3f, 0f);
    [SerializeField] private Vector3 offsetIndicadorPadrao = new Vector3(0f, 2.8f, 0f);
    [SerializeField] private float alturaExtraSobreCabeca = 1.1f;

    [Header("Estado")]
    [SerializeField] private bool podeSerTravado = true;

    [Header("Gizmos")]
    [SerializeField] private bool mostrarGizmos = true;

    private UniversalEnemy inimigo;

    public bool EstaValido
    {
        get
        {
            if (!podeSerTravado || !isActiveAndEnabled || !gameObject.activeInHierarchy) return false;
            if (inimigo != null && inimigo.currentState == UniversalEnemy.EnemyState.Dead) return false;
            return true;
        }
    }

    void Awake()
    {
        inimigo = GetComponent<UniversalEnemy>();
        if (inimigo == null) inimigo = GetComponentInParent<UniversalEnemy>();
    }

    public Vector3 ObterPosicaoMira()
    {
        if (pontoDeMira != null) return pontoDeMira.position;
        return transform.position + offsetMiraPadrao;
    }

    public Vector3 ObterPosicaoIndicador()
    {
        if (pontoIndicador != null) return pontoIndicador.position;
        if (inimigo != null && inimigo.pontoDaCabeca != null)
        {
            return inimigo.pontoDaCabeca.position + Vector3.up * alturaExtraSobreCabeca;
        }
        return transform.position + offsetIndicadorPadrao;
    }

    public void DefinirPodeSerTravado(bool valor)
    {
        podeSerTravado = valor;
    }

    void OnDrawGizmosSelected()
    {
        if (!mostrarGizmos) return;

        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(ObterPosicaoMira(), 0.25f);

        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(ObterPosicaoIndicador(), 0.25f);
    }
}