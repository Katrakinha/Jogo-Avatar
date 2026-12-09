using UnityEngine;

public class ControladorHUDCutscene : MonoBehaviour
{
    [Header("Objetos da HUD que somem em Cutscene")]
    [SerializeField] private GameObject[] objetosParaEsconder;

    private bool ultimoEstadoCutscene;
    private bool estadoInicialAplicado;
    private bool inscritoNoEvento;

    private void OnEnable()
    {
        TentarInscrever();
    }

    private void Start()
    {
        TentarInscrever();
        AplicarEstadoAtual(true);
    }

    private void LateUpdate()
    {
        if (!inscritoNoEvento)
        {
            TentarInscrever();
        }

        AplicarEstadoAtual(false);
    }

    private void OnDisable()
    {
        if (inscritoNoEvento && GameplayLockManager.Instance != null)
        {
            GameplayLockManager.Instance.AoAlterarTravas -= AoAlterarTravas;
            inscritoNoEvento = false;
        }
    }

    private void TentarInscrever()
    {
        if (inscritoNoEvento || GameplayLockManager.Instance == null) return;

        GameplayLockManager.Instance.AoAlterarTravas += AoAlterarTravas;
        inscritoNoEvento = true;
    }

    private void AoAlterarTravas()
    {
        AplicarEstadoAtual(false);
    }

    private void AplicarEstadoAtual(bool forcar)
    {
        bool emCutscene = GameplayLockManager.Instance != null && GameplayLockManager.Instance.EmCutscene;

        if (!forcar && estadoInicialAplicado && emCutscene == ultimoEstadoCutscene)
        {
            return;
        }

        ultimoEstadoCutscene = emCutscene;
        estadoInicialAplicado = true;

        bool deveMostrar = !emCutscene;

        if (objetosParaEsconder == null) return;

        for (int i = 0; i < objetosParaEsconder.Length; i++)
        {
            if (objetosParaEsconder[i] != null && objetosParaEsconder[i].activeSelf != deveMostrar)
            {
                objetosParaEsconder[i].SetActive(deveMostrar);
            }
        }
    }
}