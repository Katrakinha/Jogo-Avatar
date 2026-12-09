using UnityEngine;
using UnityEngine.InputSystem;
using System.Collections.Generic;
using Unity.Cinemachine;
using System.Collections;

public class PlayerWaterBending : MonoBehaviour
{
    [Header("Banco de Dados")]
    public AvatarWaterData data;

    [Header("Referências Entre Scripts")]
    public IdentidadePersonagem identidade;
    public PlayerMovement scriptMovimento;
    public PlayerCombat scriptCombate;
    public PlayerWaterHook scriptGancho;

    [Header("Inputs")]
    public InputActionReference controleMirarAgua;
    public InputActionReference controleCriarGelo;

    [Header("Câmera e UI")]
    public GameObject camMiraObj;
    public GameObject camNormalObj;
    public GameObject miraUI;

    [Header("Prefabs do Gelo")]
    public GameObject prefabPilarGelo;
    public GameObject prefabHolograma;

    [Header("Configurações do Holograma")]
    public float velocidadeAnimacaoHolo = 1.5f;
    public bool cuboComPivotNoCentro = true;

    [Header("Esfera de Água Visual")]
    public GameObject prefabEsferaAgua;
    public Transform pontoEsferaAgua;
    public float alturaOrigemEsfera = 2f;
    public float velocidadePuxaoEsfera = 8f;

    [Header("Referências")]
    public Animator anim;

    private static Queue<GameObject> pilaresAtivosCompartilhados = new Queue<GameObject>();

    private bool isAimingWater = false;
    private bool estavaMirandoNoFrameAnterior = false;
    private Transform mainCam;
    private CinemachineCamera vcamMira;
    private CinemachinePanTilt panTiltMira;

    private GameObject hologramaInstancia;
    private GameObject esferaInstancia;
    private bool usouHabilidade = false;

    private bool mirandoNaAgua = false;
    private Vector3 pontoAlvoAgua;
    private Vector3 normalAlvoAgua;

    void Awake()
    {
        if (identidade == null) identidade = GetComponent<IdentidadePersonagem>();
        if (scriptMovimento == null) scriptMovimento = GetComponent<PlayerMovement>();
        if (scriptCombate == null) scriptCombate = GetComponent<PlayerCombat>();
        if (scriptGancho == null) scriptGancho = GetComponent<PlayerWaterHook>();
        if (anim == null) anim = GetComponentInChildren<Animator>();
    }

    void Start()
    {
        if (Camera.main != null) mainCam = Camera.main.transform;
        if (camMiraObj != null)
        {
            vcamMira = camMiraObj.GetComponent<CinemachineCamera>();
            panTiltMira = camMiraObj.GetComponent<CinemachinePanTilt>();
        }
    }

    void OnEnable()
    {
        if (controleMirarAgua != null) controleMirarAgua.action.Enable();
        if (controleCriarGelo != null) controleCriarGelo.action.Enable();
    }

    void OnDisable()
    {
        if (isAimingWater || estavaMirandoNoFrameAnterior)
        {
            ForcarSaidaModoMira();
        }
    }

    void Update()
    {
        if (identidade != null && !identidade.isPlayerControlled)
        {
            if (isAimingWater || estavaMirandoNoFrameAnterior)
            {
                ForcarSaidaModoMira();
            }
            return;
        }

        bool bloqueadoPorLockOn = LockOnSystem.Instancia != null && LockOnSystem.Instancia.EstaAtivoParaPersonagem(identidade);
        if (bloqueadoPorLockOn)
        {
            if (isAimingWater || estavaMirandoNoFrameAnterior)
            {
                ForcarSaidaModoMira();
            }
            return;
        }

        if (controleMirarAgua == null) return;
        if (mainCam == null && Camera.main != null) mainCam = Camera.main.transform;

        bool ganchoPreso = scriptGancho != null && scriptGancho.EstaUsandoGancho;
        bool ganchoNaMira = scriptGancho != null && scriptGancho.EstaMirandoEmGancho;

        isAimingWater = controleMirarAgua.action.IsPressed() || ganchoPreso;

        PlayerFireBending scriptFogo = GetComponent<PlayerFireBending>();
        bool fogoMirando = scriptFogo != null && scriptFogo.controleMirar != null && scriptFogo.controleMirar.action.IsPressed();

        if (isAimingWater)
        {
            if (scriptMovimento != null) scriptMovimento.isAiming = true;
            if (scriptCombate != null) scriptCombate.enabled = false;

            Transform playerRoot = scriptMovimento != null ? scriptMovimento.transform : transform;

            if (camMiraObj != null)
            {
                AtualizarAlvoCameraDeMira();

                if (!camMiraObj.activeSelf)
                {
                    camMiraObj.SetActive(true);

                    if (panTiltMira == null) panTiltMira = camMiraObj.GetComponent<CinemachinePanTilt>();
                    if (panTiltMira != null && mainCam != null)
                    {
                        panTiltMira.ReferenceFrame = CinemachinePanTilt.ReferenceFrames.World;
                        float cameraPan = mainCam.eulerAngles.y;
                        float cameraTilt = mainCam.eulerAngles.x;
                        if (cameraTilt > 180f) cameraTilt -= 360f;

                        panTiltMira.PanAxis.Value = cameraPan;
                        panTiltMira.TiltAxis.Value = cameraTilt;
                    }
                }
            }

            if (miraUI != null)
            {
                bool mostrarMiraPadrao = !ganchoPreso && !ganchoNaMira;
                if (miraUI.activeSelf != mostrarMiraPadrao) miraUI.SetActive(mostrarMiraPadrao);
            }

            if (!ganchoPreso && panTiltMira != null)
            {
                Quaternion rotacaoAlvo = Quaternion.Euler(0f, panTiltMira.PanAxis.Value, 0f);
                playerRoot.rotation = Quaternion.Slerp(playerRoot.rotation, rotacaoAlvo, 25f * Time.deltaTime);
            }

            if (!ganchoPreso && !ganchoNaMira)
            {
                AtualizarHolograma();
            }
            else
            {
                mirandoNaAgua = false;
                if (hologramaInstancia != null) hologramaInstancia.SetActive(false);
            }

            if (esferaInstancia == null && prefabEsferaAgua != null && pontoEsferaAgua != null && !ganchoPreso)
            {
                Vector3 posicaoAlta = pontoEsferaAgua.position + (Vector3.up * alturaOrigemEsfera);
                esferaInstancia = Instantiate(prefabEsferaAgua, posicaoAlta, Quaternion.identity);
                usouHabilidade = false;
            }

            if (esferaInstancia != null)
            {
                if (ganchoPreso || usouHabilidade)
                {
                    esferaInstancia.SetActive(false);
                }
                else
                {
                    esferaInstancia.SetActive(true);
                    AguaFluidaUI scriptFluido = esferaInstancia.GetComponent<AguaFluidaUI>();
                    if (scriptFluido == null || !scriptFluido.enabled)
                    {
                        esferaInstancia.transform.position = Vector3.Lerp(
                            esferaInstancia.transform.position,
                            pontoEsferaAgua.position,
                            Time.deltaTime * velocidadePuxaoEsfera
                        );
                    }
                }
            }

            if (!ganchoPreso && !ganchoNaMira && controleCriarGelo != null && controleCriarGelo.action.WasPressedThisFrame())
            {
                if (anim != null) anim.SetTrigger("CastWater");

                usouHabilidade = true;
                if (esferaInstancia != null) esferaInstancia.SetActive(false);

                TentarCriarPilarDeGelo();
            }
        }
        else if (!fogoMirando)
        {
            if (hologramaInstancia != null) hologramaInstancia.SetActive(false);
            mirandoNaAgua = false;

            if (scriptMovimento != null) scriptMovimento.isAiming = false;
            if (scriptCombate != null) scriptCombate.enabled = true;
            if (camMiraObj != null && camMiraObj.activeSelf) camMiraObj.SetActive(false);
            if (miraUI != null && miraUI.activeSelf) miraUI.SetActive(false);
        }

        if (estavaMirandoNoFrameAnterior && !isAimingWater && !fogoMirando)
        {
            if (camNormalObj != null)
            {
                camNormalObj.SetActive(false);
                camNormalObj.SetActive(true);
            }

            LimparOuDerrubarEsfera();
        }

        estavaMirandoNoFrameAnterior = isAimingWater;
        if (anim != null) anim.SetBool("IsAimingWater", isAimingWater);
    }

    private void AtualizarAlvoCameraDeMira()
    {
        if (vcamMira == null && camMiraObj != null)
        {
            vcamMira = camMiraObj.GetComponent<CinemachineCamera>();
        }

        if (vcamMira != null)
        {
            Transform alvoCam = (identidade != null && identidade.pontoDeCamera != null) ? identidade.pontoDeCamera : transform;
            if (vcamMira.Follow != alvoCam) vcamMira.Follow = alvoCam;
            if (vcamMira.LookAt != alvoCam) vcamMira.LookAt = alvoCam;
        }
    }

    private void ForcarSaidaModoMira()
    {
        isAimingWater = false;
        estavaMirandoNoFrameAnterior = false;
        mirandoNaAgua = false;

        if (hologramaInstancia != null) hologramaInstancia.SetActive(false);
        if (scriptMovimento != null) scriptMovimento.isAiming = false;
        if (scriptCombate != null) scriptCombate.enabled = true;
        if (camMiraObj != null && camMiraObj.activeSelf) camMiraObj.SetActive(false);
        if (miraUI != null && miraUI.activeSelf) miraUI.SetActive(false);
        if (anim != null) anim.SetBool("IsAimingWater", false);

        if (esferaInstancia != null)
        {
            Destroy(esferaInstancia);
            esferaInstancia = null;
        }
    }

    private void LimparOuDerrubarEsfera()
    {
        if (esferaInstancia == null) return;

        AguaFluidaUI scriptFluido = esferaInstancia.GetComponent<AguaFluidaUI>();
        if (scriptFluido != null) scriptFluido.enabled = false;

        if (!usouHabilidade && esferaInstancia.activeSelf && gameObject.activeInHierarchy)
        {
            StartCoroutine(RotinaGotaCaindo(esferaInstancia));
        }
        else
        {
            Destroy(esferaInstancia);
        }
        esferaInstancia = null;
    }

    private void AtualizarHolograma()
    {
        if (Camera.main == null || data == null) return;

        Ray ray = Camera.main.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));
        RaycastHit[] hits = Physics.RaycastAll(ray, data.alcanceDaMira, ~0, QueryTriggerInteraction.Collide);
        System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));

        foreach (RaycastHit hit in hits)
        {
            if (hit.transform == transform || hit.transform.IsChildOf(transform)) continue;
            if (hologramaInstancia != null && (hit.transform == hologramaInstancia.transform || hit.transform.IsChildOf(hologramaInstancia.transform))) continue;
            if (esferaInstancia != null && (hit.transform == esferaInstancia.transform || hit.transform.IsChildOf(esferaInstancia.transform))) continue;

            if (hit.collider.CompareTag("Agua"))
            {
                mirandoNaAgua = true;
                pontoAlvoAgua = hit.point;
                normalAlvoAgua = hit.normal;

                if (hologramaInstancia == null && prefabHolograma != null)
                {
                    hologramaInstancia = Instantiate(prefabHolograma);
                }

                if (hologramaInstancia != null)
                {
                    hologramaInstancia.SetActive(true);

                    float progressoLoop = Mathf.Repeat(Time.time * velocidadeAnimacaoHolo, 1f);
                    float alturaAnimada = Mathf.Max(0.05f, data.escalaDoPilar.y * progressoLoop);

                    hologramaInstancia.transform.rotation = Quaternion.FromToRotation(Vector3.up, normalAlvoAgua);
                    hologramaInstancia.transform.localScale = new Vector3(data.escalaDoPilar.x, alturaAnimada, data.escalaDoPilar.z);

                    if (cuboComPivotNoCentro)
                    {
                        hologramaInstancia.transform.position = pontoAlvoAgua + (normalAlvoAgua * (alturaAnimada / 2f));
                    }
                    else
                    {
                        hologramaInstancia.transform.position = pontoAlvoAgua;
                    }
                }
                return;
            }

            if (!hit.collider.isTrigger)
            {
                break;
            }
        }

        mirandoNaAgua = false;
        if (hologramaInstancia != null) hologramaInstancia.SetActive(false);
    }

    private void TentarCriarPilarDeGelo()
    {
        if (mirandoNaAgua && data != null)
        {
            if (prefabPilarGelo == null) return;

            while (pilaresAtivosCompartilhados.Count > 0 && pilaresAtivosCompartilhados.Peek() == null)
            {
                pilaresAtivosCompartilhados.Dequeue();
            }

            if (pilaresAtivosCompartilhados.Count >= data.maxPilaresSimultaneos)
            {
                GameObject pilarAntigo = pilaresAtivosCompartilhados.Dequeue();
                if (pilarAntigo != null) Destroy(pilarAntigo);
            }

            Quaternion rotacaoBase = Quaternion.FromToRotation(Vector3.up, normalAlvoAgua);
            GameObject novoPilar = Instantiate(prefabPilarGelo, pontoAlvoAgua, rotacaoBase);

            PilarDeGelo scriptPilar = novoPilar.GetComponent<PilarDeGelo>();
            if (scriptPilar != null)
            {
                scriptPilar.IniciarSubida(data.escalaDoPilar, data.tempoDeSubida);
            }

            pilaresAtivosCompartilhados.Enqueue(novoPilar);
        }
    }

    private IEnumerator RotinaGotaCaindo(GameObject gota)
    {
        Vector3 posInicial = gota.transform.position;
        Vector3 posChao = posInicial + (Vector3.down * 1.5f);
        Vector3 escalaInicial = gota.transform.localScale;

        float timer = 0f;
        float duracaoQueda = 0.3f;

        while (timer < duracaoQueda)
        {
            timer += Time.deltaTime;
            float t = timer / duracaoQueda;

            if (gota != null)
            {
                gota.transform.position = Vector3.Lerp(posInicial, posChao, t);
                gota.transform.localScale = Vector3.Lerp(escalaInicial, Vector3.zero, t);
            }
            yield return null;
        }

        if (gota != null) Destroy(gota);
    }
}