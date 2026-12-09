using UnityEngine;

public class PontoAparicaoRoku : MonoBehaviour
{
    [Header("Visual na Aba Scene")]
    [SerializeField] private bool sempreVisivel = true;
    [SerializeField] private Vector3 tamanhoCaixa = new Vector3(1.1f, 2.0f, 0.75f);
    [SerializeField] private bool pivoNoCentro = false;
    [SerializeField] private float deslocamentoAltura = 0f;
    [SerializeField] private float comprimentoSetaFrente = 1.6f;

    [Header("Cores do Gizmo")]
    [SerializeField] private Color corPreenchimento = new Color(0.15f, 0.85f, 1f, 0.22f);
    [SerializeField] private Color corContorno = new Color(0.2f, 0.95f, 1f, 0.95f);
    [SerializeField] private Color corBaseChao = new Color(0.2f, 1f, 0.65f, 0.95f);
    [SerializeField] private Color corSeta = Color.yellow;

    private void OnDrawGizmos()
    {
        if (!sempreVisivel) return;
        DesenharGuia(false);
    }

    private void OnDrawGizmosSelected()
    {
        DesenharGuia(true);
    }

    private void DesenharGuia(bool selecionado)
    {
        Matrix4x4 matrizAnterior = Gizmos.matrix;
        Gizmos.matrix = transform.localToWorldMatrix;

        float centroY = pivoNoCentro ? deslocamentoAltura : (tamanhoCaixa.y * 0.5f) + deslocamentoAltura;
        float baseY = pivoNoCentro ? (-tamanhoCaixa.y * 0.5f) + deslocamentoAltura : deslocamentoAltura;

        Vector3 centroCaixa = new Vector3(0f, centroY, 0f);
        Vector3 centroBase = new Vector3(0f, baseY + 0.02f, 0f);
        Vector3 tamanhoBase = new Vector3(tamanhoCaixa.x, 0.02f, tamanhoCaixa.z);

        Color preenchimento = corPreenchimento;
        if (selecionado)
        {
            preenchimento.a = Mathf.Clamp01(corPreenchimento.a * 1.7f);
        }

        Gizmos.color = preenchimento;
        Gizmos.DrawCube(centroCaixa, tamanhoCaixa);

        Gizmos.color = selecionado ? Color.white : corContorno;
        Gizmos.DrawWireCube(centroCaixa, tamanhoCaixa);

        Gizmos.color = corBaseChao;
        Gizmos.DrawWireCube(centroBase, tamanhoBase);

        Vector3 origemSeta = new Vector3(0f, centroY, 0f);
        Vector3 pontaSeta = origemSeta + Vector3.forward * comprimentoSetaFrente;

        Gizmos.color = corSeta;
        Gizmos.DrawLine(origemSeta, pontaSeta);
        Gizmos.DrawLine(pontaSeta, pontaSeta + new Vector3(-0.22f, 0f, -0.32f));
        Gizmos.DrawLine(pontaSeta, pontaSeta + new Vector3(0.22f, 0f, -0.32f));

        Gizmos.matrix = matrizAnterior;
    }
}