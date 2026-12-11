using UnityEngine;

[DefaultExecutionOrder(-400)]
public class PlayerStatus : MonoBehaviour
{
    [Header("Banco de Dados")]
    public AvatarStatusData data;

    [Header("Sincronizacao de Coracoes com Save")]
    [SerializeField] private bool sincronizarCoracoesComSave = true;
    [SerializeField, Min(1)] private int coracoesIniciaisNovoJogo = 3;

    private IdentidadePersonagem identidade;

    void Awake()
    {
        identidade = GetComponent<IdentidadePersonagem>();

        if (sincronizarCoracoesComSave)
        {
            SincronizarComSaveAtivo(true);
        }
    }

    void Start()
    {
        if (sincronizarCoracoesComSave && SaveDaCenaEstaAtivo())
        {
            SincronizarComSaveAtivo(true);
        }
        else
        {
            RestaurarVidaCompleta();
        }
    }

    public void SincronizarComSaveAtivo(bool restaurarVidaCompleta = false)
    {
        if (data == null || !SaveDaCenaEstaAtivo()) return;

        DadosSlotLEGO slot = SaveSystemLEGO.ObterSlotAtivo();
        int totalPedacosSalvos = (slot != null && slot.ocupado) ? slot.QuantidadeCoracoesColetados : 0;
        int pedacosPorCoracao = Mathf.Max(1, data.pedacosParaNovoCoracao);

        int coracoesAntes = data.coracoesMaximos;
        int upgrades = totalPedacosSalvos / pedacosPorCoracao;
        int resto = totalPedacosSalvos % pedacosPorCoracao;

        data.coracoesMaximos = coracoesIniciaisNovoJogo + upgrades;
        data.pedacosAtuais = resto;

        if (restaurarVidaCompleta || data.coracoesMaximos > coracoesAntes)
        {
            data.vidaAtual = data.coracoesMaximos;
        }
        else
        {
            data.vidaAtual = Mathf.Clamp(data.vidaAtual, 0f, data.coracoesMaximos);
        }
    }

    public static void SincronizarTodosComSaveAtivo(bool restaurarVidaCompleta = false)
    {
        PlayerStatus[] todos = FindObjectsByType<PlayerStatus>(FindObjectsSortMode.None);
        for (int i = 0; i < todos.Length; i++)
        {
            if (todos[i] != null)
            {
                todos[i].SincronizarComSaveAtivo(restaurarVidaCompleta);
            }
        }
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
        Debug.Log("Personagem sofreu Dano! Vida restante: " + data.vidaAtual + " Coracoes.");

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
        Debug.Log("Pegou um pedaco de coracao! (" + data.pedacosAtuais + "/" + data.pedacosParaNovoCoracao + ")");

        if (data.pedacosAtuais >= data.pedacosParaNovoCoracao)
        {
            data.pedacosAtuais = 0;
            data.coracoesMaximos++;
            data.vidaAtual = data.coracoesMaximos;
            Debug.Log("### UPGRADE! Novo limite: " + data.coracoesMaximos + " Coracoes ###");
        }
    }

    private bool SaveDaCenaEstaAtivo()
    {
        return RespawnCheckpointManager.Instance != null && RespawnCheckpointManager.Instance.SaveHabilitado;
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

        Debug.Log("GAME OVER: Aang caiu! EXPLOSAO DE LEGO!");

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