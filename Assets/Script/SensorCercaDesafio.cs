using UnityEngine;

public class SensorCercaDesafio : MonoBehaviour
{
    public DesafioPularCercas gerenciadorCercas;
    private bool jaAtivou = false;

    void OnTriggerEnter(Collider other)
    {
        if (jaAtivou) return;

        IdentidadePersonagem id = other.GetComponentInParent<IdentidadePersonagem>();
        if (id != null && !id.isPlayerControlled) return;

        PlayerStatus status = other.GetComponentInParent<PlayerStatus>();
        if (status == null && id == null) return;

        jaAtivou = true;
        if (gerenciadorCercas != null)
        {
            gerenciadorCercas.RegistrarPuloNaCerca(this);
        }
    }
}