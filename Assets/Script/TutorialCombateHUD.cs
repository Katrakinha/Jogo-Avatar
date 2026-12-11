using System.Collections.Generic;
using UnityEngine;

public class TutorialCombateHUD : MonoBehaviour
{
    private enum PersonagemHUDCombate
    {
        Nenhum,
        Aang,
        Katara
    }

    [Header("Referencias")]
    [SerializeField] private IdentidadePersonagem identidadeAang;
    [SerializeField] private IdentidadePersonagem identidadeKatara;

    [Header("Comandos por Personagem")]
    [SerializeField] private List<PedidoComandoHUD> comandosCombateAang = new List<PedidoComandoHUD>();
    [SerializeField] private List<PedidoComandoHUD> comandosCombateKatara = new List<PedidoComandoHUD>();

    private bool ativo;
    private PersonagemHUDCombate personagemAtual = PersonagemHUDCombate.Nenhum;

    private void Awake()
    {
        ResolverReferencias();
    }

    public void AtivarHUDCombate()
    {
        ResolverReferencias();
        ativo = true;
        personagemAtual = PersonagemHUDCombate.Nenhum;
        AtualizarHUDSeNecessario();
    }

    public void DesativarHUDCombate()
    {
        ativo = false;
        personagemAtual = PersonagemHUDCombate.Nenhum;

        if (BarraTutorialHUD.Instance != null)
        {
            BarraTutorialHUD.Instance.EsconderBarra();
        }
    }

    private void Update()
    {
        if (!ativo) return;
        if (GameplayLockManager.Instance != null && GameplayLockManager.Instance.EmCutscene) return;

        AtualizarHUDSeNecessario();
    }

    private void AtualizarHUDSeNecessario()
    {
        PersonagemHUDCombate proximo = DescobrirPersonagemAtivo();
        if (proximo == personagemAtual) return;

        personagemAtual = proximo;
        BarraTutorialHUD hud = BarraTutorialHUD.Instance;
        if (hud == null) return;

        List<PedidoComandoHUD> lista = personagemAtual == PersonagemHUDCombate.Katara
            ? comandosCombateKatara
            : comandosCombateAang;

        if (lista != null && lista.Count > 0)
        {
            hud.MostrarComandos(lista);
        }
        else
        {
            hud.EsconderBarra();
        }
    }

    private PersonagemHUDCombate DescobrirPersonagemAtivo()
    {
        if (identidadeKatara != null && identidadeKatara.isPlayerControlled)
        {
            return PersonagemHUDCombate.Katara;
        }

        if (identidadeAang != null && identidadeAang.isPlayerControlled)
        {
            return PersonagemHUDCombate.Aang;
        }

        IdentidadePersonagem[] todos = FindObjectsByType<IdentidadePersonagem>(FindObjectsSortMode.None);
        for (int i = 0; i < todos.Length; i++)
        {
            if (todos[i] != null && todos[i].isPlayerControlled)
            {
                return todos[i].idDoPersonagem == PersonagemID.Aang
                    ? PersonagemHUDCombate.Aang
                    : PersonagemHUDCombate.Katara;
            }
        }

        return PersonagemHUDCombate.Aang;
    }

    private void ResolverReferencias()
    {
        if (identidadeAang != null && identidadeKatara != null) return;

        IdentidadePersonagem[] todos = FindObjectsByType<IdentidadePersonagem>(FindObjectsSortMode.None);
        for (int i = 0; i < todos.Length; i++)
        {
            if (todos[i] == null) continue;

            if (todos[i].idDoPersonagem == PersonagemID.Aang)
            {
                if (identidadeAang == null) identidadeAang = todos[i];
            }
            else
            {
                if (identidadeKatara == null) identidadeKatara = todos[i];
            }
        }
    }
}