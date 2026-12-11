using System;
using UnityEngine;

public enum MecanicaJogo
{
    Movimento,
    Pulo,
    Camera,
    TrocaPersonagem,
    Combate,
    LockOn,
    InteracaoConstrucao
}

[DefaultExecutionOrder(-600)]
public class GameplayLockManager : MonoBehaviour
{
    public static GameplayLockManager Instance { get; private set; }

    public event Action AoAlterarTravas;

    [Header("Estado de Cutscene / Dialogo")]
    [SerializeField] private bool emCutscene;

    [Header("Mecanicas Liberadas")]
    [SerializeField] private bool podeMover = true;
    [SerializeField] private bool podePular = true;
    [SerializeField] private bool podeMexerCamera = true;
    [SerializeField] private bool podeTrocarPersonagem = true;
    [SerializeField] private bool podeCombater = true;
    [SerializeField] private bool podeUsarLockOn = true;
    [SerializeField] private bool podeInteragirConstruir = true;

    [Header("Integracao Automatica de Camera (Opcional)")]
    [SerializeField] private MonoBehaviour controladorInputCamera;

    public bool EmCutscene => emCutscene;
    public bool PodeMover => !emCutscene && podeMover;
    public bool PodePular => !emCutscene && podePular;
    public bool PodeMexerCamera => !emCutscene && podeMexerCamera;
    public bool PodeTrocarPersonagem => !emCutscene && podeTrocarPersonagem;
    public bool PodeCombater => !emCutscene && podeCombater;
    public bool PodeUsarLockOn => !emCutscene && podeUsarLockOn;
    public bool PodeInteragirConstruir => !emCutscene && podeInteragirConstruir;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        AplicarEstadoCamera();
    }

    private void OnValidate()
    {
        if (Application.isPlaying)
        {
            AplicarEstadoCamera();
            AoAlterarTravas?.Invoke();
        }
    }

    public static bool EstaLiberado(MecanicaJogo mecanica)
    {
        if (Instance == null)
        {
            return true;
        }

        return Instance.ConsultarMecanica(mecanica);
    }

    public bool ConsultarMecanica(MecanicaJogo mecanica)
    {
        if (emCutscene)
        {
            return false;
        }

        return mecanica switch
        {
            MecanicaJogo.Movimento => podeMover,
            MecanicaJogo.Pulo => podePular,
            MecanicaJogo.Camera => podeMexerCamera,
            MecanicaJogo.TrocaPersonagem => podeTrocarPersonagem,
            MecanicaJogo.Combate => podeCombater,
            MecanicaJogo.LockOn => podeUsarLockOn,
            MecanicaJogo.InteracaoConstrucao => podeInteragirConstruir,
            _ => true
        };
    }

    public void DefinirMecanica(MecanicaJogo mecanica, bool liberado)
    {
        switch (mecanica)
        {
            case MecanicaJogo.Movimento:
                podeMover = liberado;
                break;
            case MecanicaJogo.Pulo:
                podePular = liberado;
                break;
            case MecanicaJogo.Camera:
                podeMexerCamera = liberado;
                break;
            case MecanicaJogo.TrocaPersonagem:
                podeTrocarPersonagem = liberado;
                break;
            case MecanicaJogo.Combate:
                podeCombater = liberado;
                break;
            case MecanicaJogo.LockOn:
                podeUsarLockOn = liberado;
                break;
            case MecanicaJogo.InteracaoConstrucao:
                podeInteragirConstruir = liberado;
                break;
        }

        if (liberado && PodeSalvarMecanicaNoSlot())
        {
            SaveSystemLEGO.RegistrarMecanicaLiberada(mecanica);
        }

        AplicarEstadoCamera();
        AoAlterarTravas?.Invoke();
    }

    public void LiberarMecanica(MecanicaJogo mecanica)
    {
        DefinirMecanica(mecanica, true);
    }

    public void TravarMecanica(MecanicaJogo mecanica)
    {
        DefinirMecanica(mecanica, false);
    }

    public void DefinirModoCutscene(bool ativo)
    {
        if (emCutscene == ativo)
        {
            return;
        }

        emCutscene = ativo;
        AplicarEstadoCamera();
        AoAlterarTravas?.Invoke();
    }

    [ContextMenu("Liberar Tudo")]
    public void LiberarTudo()
    {
        podeMover = true;
        podePular = true;
        podeMexerCamera = true;
        podeTrocarPersonagem = true;
        podeCombater = true;
        podeUsarLockOn = true;
        podeInteragirConstruir = true;

        if (PodeSalvarMecanicaNoSlot())
        {
            SaveSystemLEGO.RegistrarMecanicaLiberada(MecanicaJogo.Movimento);
            SaveSystemLEGO.RegistrarMecanicaLiberada(MecanicaJogo.Pulo);
            SaveSystemLEGO.RegistrarMecanicaLiberada(MecanicaJogo.Camera);
            SaveSystemLEGO.RegistrarMecanicaLiberada(MecanicaJogo.TrocaPersonagem);
            SaveSystemLEGO.RegistrarMecanicaLiberada(MecanicaJogo.Combate);
            SaveSystemLEGO.RegistrarMecanicaLiberada(MecanicaJogo.LockOn);
            SaveSystemLEGO.RegistrarMecanicaLiberada(MecanicaJogo.InteracaoConstrucao);
        }

        AplicarEstadoCamera();
        AoAlterarTravas?.Invoke();
    }

    [ContextMenu("Travar Tudo")]
    public void TravarTudo()
    {
        podeMover = false;
        podePular = false;
        podeMexerCamera = false;
        podeTrocarPersonagem = false;
        podeCombater = false;
        podeUsarLockOn = false;
        podeInteragirConstruir = false;

        AplicarEstadoCamera();
        AoAlterarTravas?.Invoke();
    }

    private bool PodeSalvarMecanicaNoSlot()
    {
        return Application.isPlaying &&
               RespawnCheckpointManager.Instance != null &&
               RespawnCheckpointManager.Instance.SaveHabilitado &&
               !RespawnCheckpointManager.Instance.EstaAplicandoSave;
    }

    private void AplicarEstadoCamera()
    {
        if (controladorInputCamera != null)
        {
            controladorInputCamera.enabled = PodeMexerCamera;
        }
    }
}