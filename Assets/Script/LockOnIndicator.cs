using UnityEngine;

public class LockOnIndicator : MonoBehaviour
{
    [Header("Posicionamento")]
    [SerializeField] private Vector3 offsetAdicional = Vector3.zero;
    [SerializeField] private float velocidadeSuavizacaoPosicao = 18f;

    [Header("Animação Visual")]
    [SerializeField] private float amplitudeFlutuacao = 0.25f;
    [SerializeField] private float velocidadeFlutuacao = 4.5f;
    [SerializeField] private bool girarNoEixoY = true;
    [SerializeField] private float velocidadeRotacaoY = 140f;
    [SerializeField] private bool encararCamera = false;
    [SerializeField] private float velocidadeEscalaEntrada = 14f;

    private LockOnTarget alvoAtual;
    private Vector3 escalaOriginal = Vector3.one;
    private bool escalaSalva = false;
    private float tempoAnimacao = 0f;

    void Awake()
    {
        SalvarEscalaOriginal();
    }

    private void SalvarEscalaOriginal()
    {
        if (escalaSalva) return;
        escalaOriginal = transform.localScale;
        escalaSalva = true;
    }

    public void DefinirAlvo(LockOnTarget novoAlvo, bool teleportarImediatamente)
    {
        SalvarEscalaOriginal();

        if (novoAlvo == null || !novoAlvo.EstaValido)
        {
            Ocultar();
            return;
        }

        bool estavaOculto = !gameObject.activeSelf;
        alvoAtual = novoAlvo;

        if (!gameObject.activeSelf)
        {
            gameObject.SetActive(true);
        }

        if (teleportarImediatamente || estavaOculto)
        {
            transform.position = CalcularPosicaoBase();
            transform.localScale = escalaOriginal * 0.2f;
            tempoAnimacao = 0f;
        }
    }

    public void Ocultar()
    {
        alvoAtual = null;
        if (gameObject.activeSelf)
        {
            gameObject.SetActive(false);
        }
    }

    void LateUpdate()
    {
        if (alvoAtual == null || !alvoAtual.EstaValido)
        {
            Ocultar();
            return;
        }

        tempoAnimacao += Time.deltaTime;

        Vector3 posAlvo = CalcularPosicaoBase();
        float flutuacaoY = Mathf.Sin(tempoAnimacao * velocidadeFlutuacao) * amplitudeFlutuacao;
        Vector3 destinoFinal = posAlvo + Vector3.up * flutuacaoY;

        transform.position = Vector3.Lerp(transform.position, destinoFinal, velocidadeSuavizacaoPosicao * Time.deltaTime);
        transform.localScale = Vector3.Lerp(transform.localScale, escalaOriginal, velocidadeEscalaEntrada * Time.deltaTime);

        if (encararCamera && Camera.main != null)
        {
            Vector3 dirCam = Camera.main.transform.position - transform.position;
            if (dirCam.sqrMagnitude > 0.001f)
            {
                transform.rotation = Quaternion.LookRotation(-dirCam.normalized);
            }
        }
        else if (girarNoEixoY)
        {
            transform.Rotate(Vector3.up, velocidadeRotacaoY * Time.deltaTime, Space.World);
        }
    }

    private Vector3 CalcularPosicaoBase()
    {
        return alvoAtual.ObterPosicaoIndicador() + offsetAdicional;
    }
}