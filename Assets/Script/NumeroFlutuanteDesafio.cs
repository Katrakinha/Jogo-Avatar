using UnityEngine;
using TMPro;
using System.Collections;

public class NumeroFlutuanteDesafio : MonoBehaviour
{
    [Header("Referência de Texto")]
    public TMP_Text textoTMP;
    public TextMesh textoLegado;

    [Header("Visual e Movimento")]
    public bool olharParaCamera = true;
    public float duracaoPop = 0.25f;
    public float alturaFlutuacao = 0.15f;
    public float velocidadeFlutuacao = 3f;
    public bool destruirAposTempo = true;
    public float tempoDeVida = 2.5f;

    private Vector3 escalaOriginal;
    private Vector3 posicaoBase;
    private Transform alvoParaSeguir;
    private Vector3 offsetDoAlvo;

    void Awake()
    {
        escalaOriginal = transform.localScale;
        posicaoBase = transform.position;

        if (textoTMP == null) textoTMP = GetComponentInChildren<TMP_Text>();
        if (textoLegado == null) textoLegado = GetComponentInChildren<TextMesh>();
    }

    public void Configurar(int numero, Transform seguirAlvo = null, Vector3 offset = default)
    {
        AtualizarNumero(numero);
        alvoParaSeguir = seguirAlvo;
        offsetDoAlvo = offset;

        if (alvoParaSeguir != null)
        {
            posicaoBase = alvoParaSeguir.position + offsetDoAlvo;
            transform.position = posicaoBase;
        }
        else
        {
            posicaoBase = transform.position;
        }

        StartCoroutine(RotinaPopIn());

        if (destruirAposTempo)
        {
            Destroy(gameObject, tempoDeVida);
        }
    }

    public void AtualizarNumero(int numero)
    {
        string valor = numero.ToString();
        if (textoTMP != null) textoTMP.text = valor;
        if (textoLegado != null) textoLegado.text = valor;
    }

    private IEnumerator RotinaPopIn()
    {
        transform.localScale = Vector3.zero;
        float timer = 0f;

        while (timer < duracaoPop)
        {
            timer += Time.deltaTime;
            float t = Mathf.Clamp01(timer / Mathf.Max(0.01f, duracaoPop));
            float curva = Mathf.SmoothStep(0f, 1f, t);
            transform.localScale = Vector3.Lerp(Vector3.zero, escalaOriginal, curva);
            yield return null;
        }

        transform.localScale = escalaOriginal;
    }

    void LateUpdate()
    {
        if (alvoParaSeguir != null)
        {
            posicaoBase = alvoParaSeguir.position + offsetDoAlvo;
        }

        float offsetY = Mathf.Sin(Time.time * velocidadeFlutuacao) * alturaFlutuacao;
        transform.position = posicaoBase + Vector3.up * offsetY;

        if (olharParaCamera && Camera.main != null)
        {
            Vector3 dir = transform.position - Camera.main.transform.position;
            if (dir.sqrMagnitude > 0.001f)
            {
                transform.rotation = Quaternion.LookRotation(dir);
            }
        }
    }
}