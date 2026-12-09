using UnityEngine;
using UnityEngine.InputSystem;
using System.Collections.Generic;

public class MenuControlesStart : MonoBehaviour
{
    [Header("Controle (Botão Start)")]
    public InputActionReference controleStart;

    [Header("Referências da UI")]
    public GameObject painelControles;
    public IntroDialogoInicial introDialogo;

    [Header("Pausa ao Abrir")]
    public bool pausarTempoAoAbrir = true;
    public bool bloquearPlayersAoAbrir = true;

    private bool painelAberto = false;
    private List<PlayerMovement> movimentosDesativados = new List<PlayerMovement>();
    private List<PlayerCombat> combatesDesativados = new List<PlayerCombat>();

    void OnEnable()
    {
        if (controleStart != null && controleStart.action != null)
        {
            controleStart.action.Enable();
        }
    }

    void OnDisable()
    {
        if (painelAberto)
        {
            FecharPainel();
        }

        if (controleStart != null && controleStart.action != null)
        {
            controleStart.action.Disable();
        }
    }

    void Start()
    {
        if (introDialogo == null)
        {
            introDialogo = FindAnyObjectByType<IntroDialogoInicial>();
        }

        if (painelControles != null)
        {
            painelControles.SetActive(false);
        }
        painelAberto = false;
    }

    void Update()
    {
        if (StartFoiApertadoNesteFrame())
        {
            if (painelAberto)
            {
                FecharPainel();
            }
            else if (PodeAbrirPainel())
            {
                AbrirPainel();
            }
        }
    }

    private bool PodeAbrirPainel()
    {
        if (painelControles == null) return false;
        if (introDialogo != null && introDialogo.painelDialogo != null && introDialogo.painelDialogo.activeInHierarchy)
        {
            return false;
        }
        return true;
    }

    private bool StartFoiApertadoNesteFrame()
    {
        if (controleStart != null && controleStart.action != null && controleStart.action.WasPressedThisFrame())
        {
            return true;
        }

        if (Gamepad.current != null && Gamepad.current.startButton.wasPressedThisFrame)
        {
            return true;
        }

        return false;
    }

    public void AbrirPainel()
    {
        if (painelControles == null) return;

        painelAberto = true;
        painelControles.SetActive(true);

        if (pausarTempoAoAbrir)
        {
            Time.timeScale = 0f;
        }

        if (bloquearPlayersAoAbrir)
        {
            TravarPlayers();
        }
    }

    public void FecharPainel()
    {
        painelAberto = false;

        if (painelControles != null)
        {
            painelControles.SetActive(false);
        }

        if (pausarTempoAoAbrir)
        {
            Time.timeScale = 1f;
        }

        DestravarPlayers();
    }

    private void TravarPlayers()
    {
        movimentosDesativados.Clear();
        combatesDesativados.Clear();

        PlayerMovement[] movimentos = FindObjectsByType<PlayerMovement>(FindObjectsSortMode.None);
        for (int i = 0; i < movimentos.Length; i++)
        {
            if (movimentos[i] != null && movimentos[i].enabled)
            {
                movimentos[i].currentSpeed = 0f;
                movimentos[i].enabled = false;
                movimentosDesativados.Add(movimentos[i]);
            }
        }

        PlayerCombat[] combates = FindObjectsByType<PlayerCombat>(FindObjectsSortMode.None);
        for (int i = 0; i < combates.Length; i++)
        {
            if (combates[i] != null && combates[i].enabled)
            {
                combates[i].enabled = false;
                combatesDesativados.Add(combates[i]);
            }
        }
    }

    private void DestravarPlayers()
    {
        for (int i = 0; i < movimentosDesativados.Count; i++)
        {
            if (movimentosDesativados[i] != null)
            {
                movimentosDesativados[i].enabled = true;
            }
        }

        for (int i = 0; i < combatesDesativados.Count; i++)
        {
            if (combatesDesativados[i] != null)
            {
                combatesDesativados[i].enabled = true;
            }
        }

        movimentosDesativados.Clear();
        combatesDesativados.Clear();
    }
}