using UnityEngine;
using UnityEngine.InputSystem;
using TMPro;
using System.Collections;
using System.Collections.Generic;

public class IntroDialogoInicial : MonoBehaviour
{
    [Header("Controle (Botão X)")]
    public InputActionReference controleAvancar;

    [Header("Referências da UI")]
    public GameObject painelDialogo;
    public TMP_Text textoDialogo;
    public GameObject objetoAvisoAvancar;

    [Header("Textos e Velocidade")]
    [TextArea(3, 5)]
    public string[] falas;
    public float velocidadeEscrita = 0.035f;
    public float atrasoAntesDeLiberarInput = 0.2f;

    private List<PlayerMovement> movimentosTravados = new List<PlayerMovement>();
    private List<PlayerCombat> combatesTravados = new List<PlayerCombat>();

    private int indiceFalaAtual = 0;
    private bool dialogoAtivo = false;
    private bool escrevendoAgora = false;
    private float timerInput = 0f;
    private Coroutine rotinaEscrita;

    void OnEnable()
    {
        if (controleAvancar != null && controleAvancar.action != null)
        {
            controleAvancar.action.Enable();
        }
    }

    void OnDisable()
    {
        if (controleAvancar != null && controleAvancar.action != null)
        {
            controleAvancar.action.Disable();
        }
    }

    void Start()
    {
        if (falas == null || falas.Length == 0)
        {
            if (painelDialogo != null) painelDialogo.SetActive(false);
            return;
        }

        IniciarIntro();
    }

    public void IniciarIntro()
    {
        dialogoAtivo = true;
        indiceFalaAtual = 0;
        timerInput = 0f;

        TravarPlayers();

        if (painelDialogo != null) painelDialogo.SetActive(true);
        if (objetoAvisoAvancar != null) objetoAvisoAvancar.SetActive(false);

        MostrarFalaAtual();
    }

    void Update()
    {
        if (!dialogoAtivo) return;

        timerInput += Time.deltaTime;
        if (timerInput < atrasoAntesDeLiberarInput) return;

        if (BotaoAvancarFoiApertado())
        {
            if (escrevendoAgora)
            {
                CompletarFalaImediatamente();
            }
            else
            {
                AvancarParaProximaFala();
            }
        }
    }

    private bool BotaoAvancarFoiApertado()
    {
        if (controleAvancar != null && controleAvancar.action != null)
        {
            if (controleAvancar.action.WasPressedThisFrame()) return true;
        }

        if (Gamepad.current != null && Gamepad.current.buttonSouth.wasPressedThisFrame)
        {
            return true;
        }

        if (Keyboard.current != null && (Keyboard.current.xKey.wasPressedThisFrame || Keyboard.current.spaceKey.wasPressedThisFrame))
        {
            return true;
        }

        return false;
    }

    private void MostrarFalaAtual()
    {
        if (rotinaEscrita != null) StopCoroutine(rotinaEscrita);
        rotinaEscrita = StartCoroutine(RotinaEscreverTexto(falas[indiceFalaAtual]));
    }

    private IEnumerator RotinaEscreverTexto(string textoCompleto)
    {
        escrevendoAgora = true;
        if (objetoAvisoAvancar != null) objetoAvisoAvancar.SetActive(false);
        if (textoDialogo != null) textoDialogo.text = "";

        for (int i = 0; i < textoCompleto.Length; i++)
        {
            if (textoDialogo != null)
            {
                textoDialogo.text += textoCompleto[i];
            }
            yield return new WaitForSeconds(velocidadeEscrita);
        }

        escrevendoAgora = false;
        if (objetoAvisoAvancar != null) objetoAvisoAvancar.SetActive(true);
    }

    private void CompletarFalaImediatamente()
    {
        if (rotinaEscrita != null) StopCoroutine(rotinaEscrita);
        if (textoDialogo != null) textoDialogo.text = falas[indiceFalaAtual];
        escrevendoAgora = false;
        if (objetoAvisoAvancar != null) objetoAvisoAvancar.SetActive(true);
    }

    private void AvancarParaProximaFala()
    {
        indiceFalaAtual++;

        if (indiceFalaAtual < falas.Length)
        {
            MostrarFalaAtual();
        }
        else
        {
            FinalizarIntro();
        }
    }

    private void FinalizarIntro()
    {
        dialogoAtivo = false;
        if (painelDialogo != null) painelDialogo.SetActive(false);
        if (objetoAvisoAvancar != null) objetoAvisoAvancar.SetActive(false);
        DestravarPlayers();
    }

    private void TravarPlayers()
    {
        movimentosTravados.Clear();
        combatesTravados.Clear();

        PlayerMovement[] movimentos = FindObjectsByType<PlayerMovement>(FindObjectsSortMode.None);
        for (int i = 0; i < movimentos.Length; i++)
        {
            if (movimentos[i] != null && movimentos[i].enabled)
            {
                movimentos[i].currentSpeed = 0f;
                movimentos[i].enabled = false;
                movimentosTravados.Add(movimentos[i]);

                Rigidbody rb = movimentos[i].GetComponent<Rigidbody>();
                if (rb != null)
                {
                    rb.linearVelocity = new Vector3(0f, rb.linearVelocity.y, 0f);
                }
            }
        }

        PlayerCombat[] combates = FindObjectsByType<PlayerCombat>(FindObjectsSortMode.None);
        for (int i = 0; i < combates.Length; i++)
        {
            if (combates[i] != null && combates[i].enabled)
            {
                combates[i].enabled = false;
                combatesTravados.Add(combates[i]);
            }
        }
    }

    private void DestravarPlayers()
    {
        for (int i = 0; i < movimentosTravados.Count; i++)
        {
            if (movimentosTravados[i] != null)
            {
                movimentosTravados[i].enabled = true;
            }
        }

        for (int i = 0; i < combatesTravados.Count; i++)
        {
            if (combatesTravados[i] != null)
            {
                combatesTravados[i].enabled = true;
            }
        }

        movimentosTravados.Clear();
        combatesTravados.Clear();
    }
}