using UnityEngine;

public class DesafioPlataforma : MonoBehaviour
{
    public ReveladorDeCoracao revelador;
    private bool concluido = false;

    void OnTriggerEnter(Collider other)
    {
        if (concluido) return;

        IdentidadePersonagem id = other.GetComponentInParent<IdentidadePersonagem>();
        if (id != null && !id.isPlayerControlled) return;

        PlayerStatus status = other.GetComponentInParent<PlayerStatus>();
        if (status == null && id == null) return;

        concluido = true;
        if (revelador != null)
        {
            revelador.RevelarCoracao();
        }
    }
}