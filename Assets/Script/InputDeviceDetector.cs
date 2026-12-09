using System;
using UnityEngine;
using UnityEngine.InputSystem;

public enum TipoDispositivo
{
    TecladoMouse,
    PlayStation,
    Xbox,
    Switch,
    ControleGenerico
}

public class InputDeviceDetector : MonoBehaviour
{
    public static InputDeviceDetector Instance { get; private set; }

    public event Action<TipoDispositivo> AoTrocarDispositivo;

    [Header("Configuracao")]
    [SerializeField] private InputActionAsset inputActions;
    [SerializeField] private float sensibilidadeMinimaMouse = 5f;

    [Header("Debug / Teste no Editor")]
    [SerializeField] private bool habilitarAtalhosDeTeste = true;
    [SerializeField] private bool mostrarLogsTroca = true;
    [SerializeField] private bool forcarDispositivo;
    [SerializeField] private TipoDispositivo dispositivoForcado = TipoDispositivo.PlayStation;
    [SerializeField] private TipoDispositivo dispositivoDetectado = TipoDispositivo.TecladoMouse;

    public TipoDispositivo DispositivoAtual => forcarDispositivo ? dispositivoForcado : dispositivoDetectado;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
    }

    private void OnEnable()
    {
        InputSystem.onActionChange += AoMudarAcao;
    }

    private void OnDisable()
    {
        InputSystem.onActionChange -= AoMudarAcao;
    }

    private void Update()
    {
        if (!habilitarAtalhosDeTeste || Keyboard.current == null)
        {
            return;
        }

        if (Keyboard.current.f1Key.wasPressedThisFrame)
        {
            ForcarDispositivoParaTeste(TipoDispositivo.TecladoMouse);
        }
        else if (Keyboard.current.f2Key.wasPressedThisFrame)
        {
            ForcarDispositivoParaTeste(TipoDispositivo.PlayStation);
        }
        else if (Keyboard.current.f3Key.wasPressedThisFrame)
        {
            ForcarDispositivoParaTeste(TipoDispositivo.Xbox);
        }
        else if (Keyboard.current.f4Key.wasPressedThisFrame)
        {
            ForcarDispositivoParaTeste(TipoDispositivo.Switch);
        }
        else if (Keyboard.current.f5Key.wasPressedThisFrame)
        {
            ForcarDispositivoParaTeste(TipoDispositivo.ControleGenerico);
        }
        else if (Keyboard.current.f6Key.wasPressedThisFrame)
        {
            VoltarParaModoAutomatico();
        }
    }

    private void OnValidate()
    {
        if (Application.isPlaying)
        {
            AoTrocarDispositivo?.Invoke(DispositivoAtual);
        }
    }

    public void ForcarDispositivoParaTeste(TipoDispositivo tipo)
    {
        forcarDispositivo = true;
        dispositivoForcado = tipo;

        if (mostrarLogsTroca)
        {
            Debug.Log("[InputDeviceDetector] Teste forcado para: " + tipo);
        }

        AoTrocarDispositivo?.Invoke(DispositivoAtual);
    }

    public void VoltarParaModoAutomatico()
    {
        forcarDispositivo = false;

        if (mostrarLogsTroca)
        {
            Debug.Log("[InputDeviceDetector] Voltou ao modo automatico: " + dispositivoDetectado);
        }

        AoTrocarDispositivo?.Invoke(DispositivoAtual);
    }

    private void AoMudarAcao(object obj, InputActionChange change)
    {
        if (change != InputActionChange.ActionStarted && change != InputActionChange.ActionPerformed)
        {
            return;
        }

        if (obj is not InputAction action)
        {
            return;
        }

        if (inputActions != null && action.actionMap?.asset != inputActions)
        {
            return;
        }

        InputControl control = action.activeControl;
        if (control == null || control.device == null)
        {
            return;
        }

        InputDevice device = control.device;

        if (device is Mouse mouse && !AlgumBotaoMousePressionado(mouse))
        {
            if (mouse.delta.ReadValue().magnitude < sensibilidadeMinimaMouse)
            {
                return;
            }
        }

        TipoDispositivo novoTipo = IdentificarDispositivo(device);

        if (novoTipo != dispositivoDetectado)
        {
            dispositivoDetectado = novoTipo;

            if (!forcarDispositivo)
            {
                if (mostrarLogsTroca)
                {
                    Debug.Log("[InputDeviceDetector] Dispositivo detectado: " + dispositivoDetectado);
                }

                AoTrocarDispositivo?.Invoke(dispositivoDetectado);
            }
        }
    }

    private bool AlgumBotaoMousePressionado(Mouse mouse)
    {
        return mouse.leftButton.isPressed || mouse.rightButton.isPressed || mouse.middleButton.isPressed;
    }

    private TipoDispositivo IdentificarDispositivo(InputDevice device)
    {
        if (device is Keyboard || device is Mouse)
        {
            return TipoDispositivo.TecladoMouse;
        }

        if (device is Gamepad)
        {
            string info = $"{device.layout} {device.name} {device.displayName} {device.description.manufacturer} {device.description.product}".ToLowerInvariant();

            if (info.Contains("dualshock") || info.Contains("dualsense") || info.Contains("playstation") || info.Contains("sony") || info.Contains("ps4") || info.Contains("ps5"))
            {
                return TipoDispositivo.PlayStation;
            }

            if (info.Contains("xbox") || info.Contains("xinput") || info.Contains("microsoft"))
            {
                return TipoDispositivo.Xbox;
            }

            if (info.Contains("switch") || info.Contains("nintendo") || info.Contains("joy-con") || info.Contains("joycon") || info.Contains("pro controller"))
            {
                return TipoDispositivo.Switch;
            }

            return TipoDispositivo.ControleGenerico;
        }

        return dispositivoDetectado;
    }
}