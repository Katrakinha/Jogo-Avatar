using UnityEngine;
using System.Collections;

public class PedacoCoracaoColetavel : MonoBehaviour
{
    [Header("Animação de Aparição")]
    public float duracaoAparicao = 1.2f;
    public float velocidadeGiroAparicao = 720f;

    [Header("Animação Idle (Flutuando)")]
    public float velocidadeGiroIdle = 90f;
    public float alturaFlutuacao = 0.25f;
    public float velocidadeFlutuacao = 2.5f;

    [Header("Efeitos (Opcional)")]
    public GameObject vfxColeta;

    private Vector3 escalaFinal;
    private Vector3 posicaoBase;
    private bool podeColetar = false;
    private bool jaColetado = false;

    void Awake()
    {
        escalaFinal = transform.localScale;
        posicaoBase = transform.position;
    }

    public void IniciarAparicao()
    {
        posicaoBase = transform.position;
        podeColetar = false;
        transform.localScale = Vector3.zero;
        StartCoroutine(RotinaAparicao());
    }

    private IEnumerator RotinaAparicao()
    {
        float timer = 0f;

        while (timer < duracaoAparicao)
        {
            timer += Time.deltaTime;
            float t = Mathf.Clamp01(timer / Mathf.Max(0.01f, duracaoAparicao));
            float curva = Mathf.SmoothStep(0f, 1f, t);

            transform.localScale = Vector3.Lerp(Vector3.zero, escalaFinal, curva);
            transform.Rotate(Vector3.up, velocidadeGiroAparicao * Time.deltaTime, Space.World);
            yield return null;
        }

        transform.localScale = escalaFinal;
        podeColetar = true;
    }

    void Update()
    {
        if (!podeColetar) return;

        transform.Rotate(Vector3.up, velocidadeGiroIdle * Time.deltaTime, Space.World);
        float offsetY = Mathf.Sin(Time.time * velocidadeFlutuacao) * alturaFlutuacao;
        transform.position = posicaoBase + Vector3.up * offsetY;
    }

    void OnTriggerEnter(Collider other)
    {
        if (!podeColetar || jaColetado) return;

        PlayerStatus status = other.GetComponentInParent<PlayerStatus>();
        if (status == null) return;

        jaColetado = true;
        status.ColetarPedacoDeCoracao();

        if (vfxColeta != null)
        {
            Instantiate(vfxColeta, transform.position, Quaternion.identity);
        }

        Destroy(gameObject);
    }
}