using UnityEngine;

public class PlayerStatus : MonoBehaviour
{
    [Header("Banco de Dados")]
    public AvatarStatusData data;

    private IdentidadePersonagem identidade;

    void Awake()
    {
        identidade = GetComponent<IdentidadePersonagem>();
    }

    void Start()
    {
        RestaurarVidaCompleta();
    }

    public void RestaurarVidaCompleta()
    {
        if (data != null)
        {
            data.vidaAtual = data.coracoesMaximos;
        }
    }

    public void ReceberDano(float dano, float forcaKnockback, Transform atacante)
    {
        if (data == null || data.vidaAtual <= 0) return;
        if (RespawnCheckpointManager.Instance != null && RespawnCheckpointManager.Instance.EstaRespawnando) return;

        data.vidaAtual -= dano;
        Debug.Log("Personagem sofreu Dano! Vida restante: " + data.vidaAtual + " Corações.");

        LegoExplosion efeitosLego = GetComponent<LegoExplosion>();
        if (efeitosLego != null) efeitosLego.PiscarVermelho();

        if (data.vidaAtual <= 0)
        {
            Morrer();
        }
    }

    public void ColetarPedacoDeCoracao()
    {
        if (data == null) return;

        data.pedacosAtuais++;
        Debug.Log("Pegou um pedaço de coração! (" + data.pedacosAtuais + "/" + data.pedacosParaNovoCoracao + ")");

        if (data.pedacosAtuais >= data.pedacosParaNovoCoracao)
        {
            data.pedacosAtuais = 0;
            data.coracoesMaximos++;
            data.vidaAtual = data.coracoesMaximos;
            Debug.Log("### UPGRADE! Novo limite: " + data.coracoesMaximos + " Corações ###");
        }
    }

    private void Morrer()
    {
        if (RespawnCheckpointManager.Instance != null)
        {
            if (identidade == null || identidade.isPlayerControlled)
            {
                RespawnCheckpointManager.Instance.MorrerERespawnar(false);
            }
            else
            {
                RestaurarVidaCompleta();
            }
            return;
        }

        Debug.Log("GAME OVER: Aang caiu! EXPLOSÃO DE LEGO!");

        LegoExplosion explosao = GetComponent<LegoExplosion>();
        if (explosao != null)
        {
            explosao.Explodir();
        }
        else
        {
            Destroy(gameObject);
        }
    }
}