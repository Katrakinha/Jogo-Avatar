using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

public class PauseMenuController : MonoBehaviour
{
    [Header("Referencias de UI")]
    [SerializeField] private GameObject painelPause;
    [SerializeField] private GameObject primeiroBotaoSelecionado;

    [Header("Input")]
    [SerializeField] private bool usarTeclaEscapeEStartPadrao = true;
    [SerializeField] private InputActionReference acaoPauseOpcional;
    [SerializeField] private bool bloquearPauseEmCutscene = true;

    [Header("Cursor e Navegacao")]
    [SerializeField] private bool travarCursorAoDespausar = true;
    [SerializeField] private string nomeCenaMenuPrincipal = "MainMenu";
    [SerializeField] private bool usarFadeAoIrParaMenu = true;

    [Header("Eventos Opcionais")]
    [SerializeField] private UnityEvent aoPausar;
    [SerializeField] private UnityEvent aoDespausar;

    private bool estaPausado;
    private bool saindoParaMenu;

    public bool EstaPausado => estaPausado;

    private void Awake()
    {
        if (painelPause != null)
        {
            painelPause.SetActive(false);
        }

        estaPausado = false;
        saindoParaMenu = false;
    }

    private void OnEnable()
    {
        if (acaoPauseOpcional != null && acaoPauseOpcional.action != null)
        {
            acaoPauseOpcional.action.performed += AoAcionarInputPause;
            acaoPauseOpcional.action.Enable();
        }
    }

    private void OnDisable()
    {
        if (acaoPauseOpcional != null && acaoPauseOpcional.action != null)
        {
            acaoPauseOpcional.action.performed -= AoAcionarInputPause;
        }
    }

    private void Update()
    {
        if (!usarTeclaEscapeEStartPadrao || saindoParaMenu) return;

        if (PressionouBotaoPausePadrao())
        {
            AlternarPause();
        }
    }

    public void AlternarPause()
    {
        if (saindoParaMenu) return;

        if (estaPausado)
        {
            RetomarJogo();
        }
        else
        {
            PausarJogo();
        }
    }

    public void PausarJogo()
    {
        if (estaPausado || saindoParaMenu) return;

        if (bloquearPauseEmCutscene &&
            GameplayLockManager.Instance != null &&
            GameplayLockManager.Instance.EmCutscene)
        {
            return;
        }

        estaPausado = true;
        Time.timeScale = 0f;

        if (painelPause != null)
        {
            painelPause.SetActive(true);
        }

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        SelecionarBotaoInicial();
        aoPausar?.Invoke();
    }

    public void RetomarJogo()
    {
        if (!estaPausado || saindoParaMenu) return;

        estaPausado = false;
        Time.timeScale = 1f;

        if (painelPause != null)
        {
            painelPause.SetActive(false);
        }

        if (EventSystem.current != null)
        {
            EventSystem.current.SetSelectedGameObject(null);
        }

        if (travarCursorAoDespausar)
        {
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }

        aoDespausar?.Invoke();
    }

    public void VoltarParaMenuPrincipal()
    {
        if (saindoParaMenu) return;

        saindoParaMenu = true;
        estaPausado = false;
        Time.timeScale = 1f;

        if (painelPause != null)
        {
            painelPause.SetActive(false);
        }

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        if (GameplayLockManager.Instance != null)
        {
            GameplayLockManager.Instance.DefinirModoCutscene(true);
        }

        if (usarFadeAoIrParaMenu && RespawnCheckpointManager.Instance != null)
        {
            RespawnCheckpointManager.Instance.CarregarCenaComFade(nomeCenaMenuPrincipal);
        }
        else
        {
            SceneManager.LoadScene(nomeCenaMenuPrincipal);
        }
    }

    private void OnDestroy()
    {
        Time.timeScale = 1f;
    }

    private void AoAcionarInputPause(InputAction.CallbackContext contexto)
    {
        AlternarPause();
    }

    private bool PressionouBotaoPausePadrao()
    {
        if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            return true;
        }

        var gamepads = Gamepad.all;
        for (int i = 0; i < gamepads.Count; i++)
        {
            if (gamepads[i] != null && gamepads[i].startButton.wasPressedThisFrame)
            {
                return true;
            }
        }

        return false;
    }

    private void SelecionarBotaoInicial()
    {
        if (primeiroBotaoSelecionado == null || EventSystem.current == null) return;

        EventSystem.current.SetSelectedGameObject(null);
        EventSystem.current.SetSelectedGameObject(primeiroBotaoSelecionado);
    }
}