using UnityEngine;
using System.Collections.Generic;

public class DesafioPularCercas : MonoBehaviour
{
    public ReveladorDeCoracao revelador;
    public int totalDeCercas = 3;

    [Header("Texto de Contagem (1, 2, 3)")]
    public GameObject prefabTextoNumero;
    public Vector3 offsetAlturaTexto = new Vector3(0f, 1.5f, 0f);

    [Header("Status (Somente Leitura)")]
    public int cercasPuladas = 0;

    private HashSet<SensorCercaDesafio> cercasRegistradas = new HashSet<SensorCercaDesafio>();
    private bool concluido = false;

    public void RegistrarPuloNaCerca(SensorCercaDesafio sensor)
    {
        if (concluido || sensor == null) return;
        if (cercasRegistradas.Contains(sensor)) return;

        cercasRegistradas.Add(sensor);
        cercasPuladas = cercasRegistradas.Count;

        if (prefabTextoNumero != null)
        {
            Vector3 posTexto = sensor.transform.position + offsetAlturaTexto;
            GameObject textoObj = Instantiate(prefabTextoNumero, posTexto, Quaternion.identity);
            NumeroFlutuanteDesafio scriptNumero = textoObj.GetComponent<NumeroFlutuanteDesafio>();
            if (scriptNumero != null)
            {
                scriptNumero.Configurar(cercasPuladas);
            }
        }

        if (cercasPuladas >= totalDeCercas)
        {
            concluido = true;
            if (revelador != null)
            {
                revelador.RevelarCoracao();
            }
        }
    }
}