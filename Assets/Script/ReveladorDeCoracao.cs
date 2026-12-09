using UnityEngine;
using Unity.Cinemachine;
using System.Collections;

public class ReveladorDeCoracao : MonoBehaviour
{
    [Header("Coração e Posição")]
    public GameObject prefabPedacoCoracao;
    public Transform pontoSpawnCoracao;
    public Vector3 rotacaoExtraEmPe = new Vector3(-90f, 0f, 0f);
    public GameObject vfxSurgimento;

    [Header("Câmera de Foco (Cinemachine)")]
    public GameObject camFocoObj;
    public Transform pontoPosicaoCameraOpcional;
    public Vector3 offsetCameraAutomatico = new Vector3(0f, 2.5f, -6.5f);

    [Header("Tempos da Cinemática")]
    public float atrasoAntesDeNascer = 0.5f;
    public float tempoExtraFocado = 0.8f;

    private bool jaRevelou = false;

    public void RevelarCoracao()
    {
        if (jaRevelou) return;
        jaRevelou = true;
        StartCoroutine(RotinaRevelacao());
    }

    private IEnumerator RotinaRevelacao()
    {
        Transform alvoSpawn = pontoSpawnCoracao != null ? pontoSpawnCoracao : transform;

        if (camFocoObj != null)
        {
            if (pontoPosicaoCameraOpcional != null)
            {
                camFocoObj.transform.position = pontoPosicaoCameraOpcional.position;
            }
            else
            {
                camFocoObj.transform.position = alvoSpawn.position + offsetCameraAutomatico;
            }

            CinemachineCamera vcam = camFocoObj.GetComponent<CinemachineCamera>();
            if (vcam != null)
            {
                vcam.LookAt = alvoSpawn;
            }
            else
            {
                camFocoObj.transform.LookAt(alvoSpawn);
            }

            camFocoObj.SetActive(true);
        }

        yield return new WaitForSeconds(atrasoAntesDeNascer);

        float tempoAnimacao = 1.2f;

        if (vfxSurgimento != null)
        {
            Instantiate(vfxSurgimento, alvoSpawn.position, Quaternion.identity);
        }

        if (prefabPedacoCoracao != null)
        {
            Quaternion rotacaoInicial = prefabPedacoCoracao.transform.rotation * Quaternion.Euler(rotacaoExtraEmPe);
            GameObject coracaoObj = Instantiate(prefabPedacoCoracao, alvoSpawn.position, rotacaoInicial);
            PedacoCoracaoColetavel scriptCoracao = coracaoObj.GetComponent<PedacoCoracaoColetavel>();
            if (scriptCoracao != null)
            {
                tempoAnimacao = scriptCoracao.duracaoAparicao;
                scriptCoracao.IniciarAparicao();
            }
        }

        yield return new WaitForSeconds(tempoAnimacao + tempoExtraFocado);

        if (camFocoObj != null)
        {
            camFocoObj.SetActive(false);
        }
    }

    void OnDrawGizmos()
    {
        Transform alvo = pontoSpawnCoracao != null ? pontoSpawnCoracao : transform;
        Gizmos.color = Color.magenta;
        Gizmos.DrawWireSphere(alvo.position, 0.7f);
    }
}