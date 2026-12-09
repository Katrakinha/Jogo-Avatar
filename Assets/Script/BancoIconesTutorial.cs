using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

public enum AcaoTutorialHUD
{
    Mover = 0,
    Camera = 1,
    Pular = 2,
    TrocarPersonagem = 3,
    InteragirConstruir = 4,
    AtivarDobra = 5,
    Atacar = 6,
    LockOn = 7,
    PuxarDobra = 8,
    SegurarInteragir = 9
}

public enum TipoLeituraInputHUD
{
    Botao,
    Analogico2D,
    Eixo1D
}

[Serializable]
public class MapeamentoComandoHUD
{
    public AcaoTutorialHUD acao;
    public string textoPadrao = "Comando";

    [Header("Leitura para Acender na HUD")]
    public TipoLeituraInputHUD tipoLeitura = TipoLeituraInputHUD.Botao;
    public InputActionReference inputAction;
    public InputActionReference inputActionSecundaria;
    [Range(0.05f, 0.9f)] public float zonaMorta = 0.2f;

    [Header("Prefabs Animados por Dispositivo")]
    public GameObject prefabTecladoMouse;
    public GameObject prefabPlayStation;
    public GameObject prefabXbox;
    public GameObject prefabSwitch;
    public GameObject prefabControleGenerico;

    public GameObject ObterPrefab(TipoDispositivo dispositivo)
    {
        GameObject escolhido = dispositivo switch
        {
            TipoDispositivo.TecladoMouse => prefabTecladoMouse,
            TipoDispositivo.PlayStation => prefabPlayStation,
            TipoDispositivo.Xbox => prefabXbox,
            TipoDispositivo.Switch => prefabSwitch,
            TipoDispositivo.ControleGenerico => prefabControleGenerico,
            _ => prefabControleGenerico
        };

        if (escolhido != null) return escolhido;
        if (prefabControleGenerico != null) return prefabControleGenerico;
        if (prefabPlayStation != null) return prefabPlayStation;
        if (prefabXbox != null) return prefabXbox;
        if (prefabSwitch != null) return prefabSwitch;
        return prefabTecladoMouse;
    }
}

[CreateAssetMenu(fileName = "BancoIconesTutorial", menuName = "Avatar/Tutorial/Banco de Icones HUD")]
public class BancoIconesTutorial : ScriptableObject
{
    [SerializeField] private List<MapeamentoComandoHUD> mapeamentos = new List<MapeamentoComandoHUD>();

    public MapeamentoComandoHUD ObterMapeamento(AcaoTutorialHUD acao)
    {
        for (int i = 0; i < mapeamentos.Count; i++)
        {
            if (mapeamentos[i] != null && mapeamentos[i].acao == acao)
            {
                return mapeamentos[i];
            }
        }

        return null;
    }
}