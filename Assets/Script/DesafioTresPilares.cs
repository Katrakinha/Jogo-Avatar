using UnityEngine;
using System.Collections.Generic;

public class DesafioTresPilares : MonoBehaviour
{
    public ReveladorDeCoracao revelador;
    public int pilaresSimultaneosNecessarios = 3;

    [Header("Texto de Contagem (1, 2, 3)")]
    public GameObject prefabTextoNumero;
    public Vector3 offsetAlturaTexto = new Vector3(0f, 2.5f, 0f);

    [Header("Status (Somente Leitura)")]
    public int pilaresAtivosAgora = 0;

    private List<PilarDeGelo> pilaresRastreados = new List<PilarDeGelo>();
    private Dictionary<PilarDeGelo, NumeroFlutuanteDesafio> textosPorPilar = new Dictionary<PilarDeGelo, NumeroFlutuanteDesafio>();
    private bool concluido = false;
    private float timerChecagem = 0f;

    void Update()
    {
        if (concluido) return;

        timerChecagem += Time.deltaTime;
        if (timerChecagem < 0.2f) return;
        timerChecagem = 0f;

        PilarDeGelo[] pilaresNaCena = FindObjectsByType<PilarDeGelo>(FindObjectsSortMode.None);
        HashSet<PilarDeGelo> ativosNesteFrame = new HashSet<PilarDeGelo>();

        for (int i = 0; i < pilaresNaCena.Length; i++)
        {
            if (pilaresNaCena[i] != null && pilaresNaCena[i].gameObject.activeInHierarchy)
            {
                ativosNesteFrame.Add(pilaresNaCena[i]);
            }
        }

        for (int i = pilaresRastreados.Count - 1; i >= 0; i--)
        {
            PilarDeGelo pilar = pilaresRastreados[i];
            if (pilar == null || !ativosNesteFrame.Contains(pilar))
            {
                if (pilar != null && textosPorPilar.TryGetValue(pilar, out NumeroFlutuanteDesafio txt) && txt != null)
                {
                    Destroy(txt.gameObject);
                }
                textosPorPilar.Remove(pilar);
                pilaresRastreados.RemoveAt(i);
            }
        }

        foreach (PilarDeGelo pilar in ativosNesteFrame)
        {
            if (!pilaresRastreados.Contains(pilar))
            {
                pilaresRastreados.Add(pilar);
                CriarTextoNoPilar(pilar, pilaresRastreados.Count);
            }
        }

        for (int i = 0; i < pilaresRastreados.Count; i++)
        {
            PilarDeGelo pilar = pilaresRastreados[i];
            if (textosPorPilar.TryGetValue(pilar, out NumeroFlutuanteDesafio txt) && txt != null)
            {
                txt.AtualizarNumero(i + 1);
            }
        }

        pilaresAtivosAgora = pilaresRastreados.Count;

        if (pilaresAtivosAgora >= pilaresSimultaneosNecessarios)
        {
            concluido = true;
            if (revelador != null)
            {
                revelador.RevelarCoracao();
            }
        }
    }

    private void CriarTextoNoPilar(PilarDeGelo pilar, int numero)
    {
        if (prefabTextoNumero == null || pilar == null) return;

        Vector3 posInicial = pilar.transform.position + offsetAlturaTexto;
        GameObject textoObj = Instantiate(prefabTextoNumero, posInicial, Quaternion.identity);
        NumeroFlutuanteDesafio scriptNumero = textoObj.GetComponent<NumeroFlutuanteDesafio>();

        if (scriptNumero != null)
        {
            scriptNumero.Configurar(numero, pilar.transform, offsetAlturaTexto);
            textosPorPilar[pilar] = scriptNumero;
        }
    }
}