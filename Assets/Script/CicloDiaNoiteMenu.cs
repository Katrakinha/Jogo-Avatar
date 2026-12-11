using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

[ExecuteAlways]
public class CicloDiaNoiteMenu : MonoBehaviour
{
    private static readonly int IdSkyTint = Shader.PropertyToID("_SkyTint");
    private static readonly int IdGroundColor = Shader.PropertyToID("_GroundColor");
    private static readonly int IdExposure = Shader.PropertyToID("_Exposure");
    private static readonly int IdAtmosphereThickness = Shader.PropertyToID("_AtmosphereThickness");
    private static readonly int IdBaseColor = Shader.PropertyToID("_BaseColor");
    private static readonly int IdColor = Shader.PropertyToID("_Color");

    [Header("Tempo do Ciclo")]
    [SerializeField, Range(0f, 1f)] private float horaDoDia = 0.42f;
    [SerializeField] private bool avancarTempoNoPlay = true;
    [SerializeField, Min(10f)] private float duracaoDiaCompletoSegundos = 180f;

    [Header("Luzes e Skybox")]
    [SerializeField] private Light luzSol;
    [SerializeField] private Light luzLuaOpcional;
    [SerializeField] private Material materialSkyboxProcedural;
    [SerializeField, Range(0f, 360f)] private float azimuteSolY = 165f;
    [SerializeField, Range(-45f, 45f)] private float inclinacaoOrbitaZ = 18f;

    [Header("Intensidades e Atmosfera")]
    [SerializeField] private AnimationCurve intensidadeSol;
    [SerializeField] private AnimationCurve intensidadeLua;
    [SerializeField] private AnimationCurve exposicaoSkybox;
    [SerializeField] private AnimationCurve espessuraAtmosfera;

    [Header("Cores ao Longo do Dia")]
    [SerializeField] private Gradient corLuzSol;
    [SerializeField] private Gradient corLuzLua;
    [SerializeField] private Gradient corAmbiente;
    [SerializeField] private Gradient corCeuSkybox;
    [SerializeField] private Gradient corChaoSkybox;

    [Header("Neblina e Mar de Nuvens")]
    [SerializeField] private bool controlarFogDaCena = true;
    [SerializeField] private Gradient corNeblina;
    [SerializeField] private List<Renderer> renderersNuvens = new List<Renderer>();
    [SerializeField] private Gradient corMarDeNuvens;

    [Header("Estrelas e Destaque da Logo a Noite")]
    [SerializeField] private Renderer rendererEstrelas;
    [SerializeField] private Color corEstrelas = new Color(0.92f, 0.95f, 1f, 1f);
    [SerializeField] private AnimationCurve visibilidadeNoite;
    [SerializeField] private Outline outlineLogoNoite;
    [SerializeField] private Color corContornoLogoNoite = new Color(0.95f, 0.96f, 1f, 0.85f);

    [Header("Gizmos")]
    [SerializeField] private bool mostrarGizmos = true;

    private MaterialPropertyBlock propBlockNuvens;
    private MaterialPropertyBlock propBlockEstrelas;
    private Material skyboxInstancia;

    public float HoraDoDia => horaDoDia;

    private void Reset()
    {
        ConfigurarPresetsPadrao();
    }

    private void OnEnable()
    {
        GarantirPresetsValidos();
        PrepararSkybox();
        AplicarAmbiente(horaDoDia);
    }

    private void OnValidate()
    {
        GarantirPresetsValidos();
        AplicarAmbiente(horaDoDia);
    }

    private void OnDisable()
    {
        if (skyboxInstancia != null)
        {
            if (RenderSettings.skybox == skyboxInstancia && materialSkyboxProcedural != null)
            {
                RenderSettings.skybox = materialSkyboxProcedural;
            }

            if (Application.isPlaying)
            {
                Destroy(skyboxInstancia);
            }
            else
            {
                DestroyImmediate(skyboxInstancia);
            }

            skyboxInstancia = null;
        }
    }

    private void Update()
    {
        if (Application.isPlaying && avancarTempoNoPlay)
        {
            horaDoDia += Time.deltaTime / Mathf.Max(10f, duracaoDiaCompletoSegundos);
            if (horaDoDia >= 1f)
            {
                horaDoDia -= 1f;
            }
        }

        AplicarAmbiente(horaDoDia);
    }

    public void DefinirHora(float novaHoraNormalizada)
    {
        horaDoDia = Mathf.Repeat(novaHoraNormalizada, 1f);
        AplicarAmbiente(horaDoDia);
    }

    private void PrepararSkybox()
    {
        if (materialSkyboxProcedural == null) return;

        if (Application.isPlaying)
        {
            if (skyboxInstancia == null)
            {
                skyboxInstancia = new Material(materialSkyboxProcedural);
            }

            RenderSettings.skybox = skyboxInstancia;
        }
        else
        {
            RenderSettings.skybox = materialSkyboxProcedural;
        }
    }

    private void AplicarAmbiente(float t)
    {
        float anguloSolX = (t * 360f) - 90f;

        if (luzSol != null)
        {
            luzSol.transform.rotation = Quaternion.Euler(anguloSolX, azimuteSolY, inclinacaoOrbitaZ);
            luzSol.color = corLuzSol.Evaluate(t);
            luzSol.intensity = Mathf.Max(0f, intensidadeSol.Evaluate(t));
            luzSol.enabled = luzSol.intensity > 0.01f;
            RenderSettings.sun = luzSol;
        }

        if (luzLuaOpcional != null)
        {
            luzLuaOpcional.transform.rotation = Quaternion.Euler(anguloSolX + 180f, azimuteSolY, inclinacaoOrbitaZ);
            luzLuaOpcional.color = corLuzLua.Evaluate(t);
            luzLuaOpcional.intensity = Mathf.Max(0f, intensidadeLua.Evaluate(t));
            luzLuaOpcional.enabled = luzLuaOpcional.intensity > 0.01f;
        }

        RenderSettings.ambientLight = corAmbiente.Evaluate(t);

        if (controlarFogDaCena)
        {
            RenderSettings.fog = true;
            RenderSettings.fogColor = corNeblina.Evaluate(t);
        }

        Material skyboxAtivo = Application.isPlaying && skyboxInstancia != null
            ? skyboxInstancia
            : materialSkyboxProcedural;

        if (skyboxAtivo != null)
        {
            if (skyboxAtivo.HasProperty(IdSkyTint))
            {
                skyboxAtivo.SetColor(IdSkyTint, corCeuSkybox.Evaluate(t));
            }
            if (skyboxAtivo.HasProperty(IdGroundColor))
            {
                skyboxAtivo.SetColor(IdGroundColor, corChaoSkybox.Evaluate(t));
            }
            if (skyboxAtivo.HasProperty(IdExposure))
            {
                skyboxAtivo.SetFloat(IdExposure, Mathf.Max(0.05f, exposicaoSkybox.Evaluate(t)));
            }
            if (skyboxAtivo.HasProperty(IdAtmosphereThickness))
            {
                skyboxAtivo.SetFloat(IdAtmosphereThickness, Mathf.Max(0.05f, espessuraAtmosfera.Evaluate(t)));
            }
        }

        AtualizarCorNuvens(corMarDeNuvens.Evaluate(t));

        float fatorNoite = Mathf.Clamp01(visibilidadeNoite.Evaluate(t));
        AtualizarEstrelas(fatorNoite);
        AtualizarContornoLogo(fatorNoite);
    }

    private void AtualizarCorNuvens(Color cor)
    {
        if (renderersNuvens == null || renderersNuvens.Count == 0) return;

        if (propBlockNuvens == null)
        {
            propBlockNuvens = new MaterialPropertyBlock();
        }

        for (int i = 0; i < renderersNuvens.Count; i++)
        {
            Renderer r = renderersNuvens[i];
            if (r == null) continue;

            r.GetPropertyBlock(propBlockNuvens);
            propBlockNuvens.SetColor(IdBaseColor, cor);
            propBlockNuvens.SetColor(IdColor, cor);
            r.SetPropertyBlock(propBlockNuvens);
        }
    }

    private void AtualizarEstrelas(float fatorNoite)
    {
        if (rendererEstrelas == null) return;

        rendererEstrelas.enabled = fatorNoite > 0.01f;
        if (!rendererEstrelas.enabled) return;

        if (propBlockEstrelas == null)
        {
            propBlockEstrelas = new MaterialPropertyBlock();
        }

        Color corFinal = new Color(
            corEstrelas.r,
            corEstrelas.g,
            corEstrelas.b,
            corEstrelas.a * fatorNoite
        );

        rendererEstrelas.GetPropertyBlock(propBlockEstrelas);
        propBlockEstrelas.SetColor(IdBaseColor, corFinal);
        propBlockEstrelas.SetColor(IdColor, corFinal);
        rendererEstrelas.SetPropertyBlock(propBlockEstrelas);
    }

    private void AtualizarContornoLogo(float fatorNoite)
    {
        if (outlineLogoNoite == null) return;

        Color cor = corContornoLogoNoite;
        cor.a *= fatorNoite;
        outlineLogoNoite.effectColor = cor;
        outlineLogoNoite.enabled = cor.a > 0.01f;
    }

    private void GarantirPresetsValidos()
    {
        if (intensidadeSol == null || intensidadeSol.length == 0 ||
            corLuzSol == null || corLuzSol.colorKeys.Length == 0)
        {
            ConfigurarPresetsPadrao();
            return;
        }

        if (visibilidadeNoite == null || visibilidadeNoite.length == 0)
        {
            visibilidadeNoite = CriarCurvaNoitePadrao();
        }
    }

    [ContextMenu("Restaurar Presets Dia e Noite")]
    private void ConfigurarPresetsPadrao()
    {
        intensidadeSol = new AnimationCurve(
            new Keyframe(0.00f, 0.00f),
            new Keyframe(0.22f, 0.00f),
            new Keyframe(0.30f, 0.85f),
            new Keyframe(0.50f, 1.30f),
            new Keyframe(0.70f, 0.80f),
            new Keyframe(0.79f, 0.00f),
            new Keyframe(1.00f, 0.00f)
        );

        intensidadeLua = new AnimationCurve(
            new Keyframe(0.00f, 0.65f),
            new Keyframe(0.22f, 0.50f),
            new Keyframe(0.29f, 0.00f),
            new Keyframe(0.72f, 0.00f),
            new Keyframe(0.80f, 0.50f),
            new Keyframe(1.00f, 0.65f)
        );

        exposicaoSkybox = new AnimationCurve(
            new Keyframe(0.00f, 0.62f),
            new Keyframe(0.22f, 0.72f),
            new Keyframe(0.30f, 1.15f),
            new Keyframe(0.50f, 1.35f),
            new Keyframe(0.72f, 1.05f),
            new Keyframe(0.82f, 0.68f),
            new Keyframe(1.00f, 0.62f)
        );

        espessuraAtmosfera = new AnimationCurve(
            new Keyframe(0.00f, 0.65f),
            new Keyframe(0.25f, 1.45f),
            new Keyframe(0.50f, 0.85f),
            new Keyframe(0.75f, 1.65f),
            new Keyframe(1.00f, 0.65f)
        );

        visibilidadeNoite = CriarCurvaNoitePadrao();

        corLuzSol = CriarGradiente(
            new Color(0.35f, 0.48f, 0.78f), 0.00f,
            new Color(1.00f, 0.62f, 0.36f), 0.26f,
            new Color(1.00f, 0.96f, 0.88f), 0.50f,
            new Color(1.00f, 0.50f, 0.25f), 0.75f,
            new Color(0.35f, 0.48f, 0.78f), 1.00f
        );

        corLuzLua = CriarGradiente(
            new Color(0.58f, 0.74f, 1.00f), 0.00f,
            new Color(0.60f, 0.76f, 1.00f), 0.50f,
            new Color(0.58f, 0.74f, 1.00f), 1.00f
        );

        corAmbiente = CriarGradiente(
            new Color(0.22f, 0.28f, 0.48f), 0.00f,
            new Color(0.56f, 0.44f, 0.42f), 0.26f,
            new Color(0.68f, 0.76f, 0.86f), 0.50f,
            new Color(0.54f, 0.36f, 0.34f), 0.75f,
            new Color(0.22f, 0.28f, 0.48f), 1.00f
        );

        corCeuSkybox = CriarGradiente(
            new Color(0.16f, 0.24f, 0.48f), 0.00f,
            new Color(0.68f, 0.48f, 0.45f), 0.26f,
            new Color(0.52f, 0.68f, 0.88f), 0.50f,
            new Color(0.75f, 0.42f, 0.32f), 0.75f,
            new Color(0.16f, 0.24f, 0.48f), 1.00f
        );

        corChaoSkybox = CriarGradiente(
            new Color(0.18f, 0.25f, 0.44f), 0.00f,
            new Color(0.84f, 0.68f, 0.58f), 0.26f,
            new Color(0.86f, 0.90f, 0.95f), 0.50f,
            new Color(0.78f, 0.52f, 0.42f), 0.75f,
            new Color(0.18f, 0.25f, 0.44f), 1.00f
        );

        corNeblina = CriarGradiente(
            new Color(0.17f, 0.23f, 0.40f), 0.00f,
            new Color(0.88f, 0.72f, 0.62f), 0.26f,
            new Color(0.86f, 0.90f, 0.94f), 0.50f,
            new Color(0.82f, 0.54f, 0.42f), 0.75f,
            new Color(0.17f, 0.23f, 0.40f), 1.00f
        );

        corMarDeNuvens = CriarGradiente(
            new Color(0.32f, 0.40f, 0.62f, 0.65f), 0.00f,
            new Color(1.00f, 0.82f, 0.68f, 0.70f), 0.26f,
            new Color(0.97f, 0.98f, 1.00f, 0.72f), 0.50f,
            new Color(1.00f, 0.68f, 0.52f, 0.70f), 0.75f,
            new Color(0.32f, 0.40f, 0.62f, 0.65f), 1.00f
        );
    }

    private AnimationCurve CriarCurvaNoitePadrao()
    {
        return new AnimationCurve(
            new Keyframe(0.00f, 1.00f),
            new Keyframe(0.20f, 0.90f),
            new Keyframe(0.28f, 0.00f),
            new Keyframe(0.74f, 0.00f),
            new Keyframe(0.83f, 0.95f),
            new Keyframe(1.00f, 1.00f)
        );
    }

    private Gradient CriarGradiente(params object[] paresCorTempo)
    {
        int quantidade = paresCorTempo.Length / 2;
        GradientColorKey[] colorKeys = new GradientColorKey[quantidade];
        GradientAlphaKey[] alphaKeys = new GradientAlphaKey[quantidade];

        for (int i = 0; i < quantidade; i++)
        {
            Color cor = (Color)paresCorTempo[i * 2];
            float tempo = (float)paresCorTempo[i * 2 + 1];
            colorKeys[i] = new GradientColorKey(cor, tempo);
            alphaKeys[i] = new GradientAlphaKey(cor.a, tempo);
        }

        Gradient gradiente = new Gradient();
        gradiente.SetKeys(colorKeys, alphaKeys);
        return gradiente;
    }

    private void OnDrawGizmosSelected()
    {
        if (!mostrarGizmos || luzSol == null) return;

        Gizmos.color = Color.yellow;
        Vector3 origem = transform.position;
        Vector3 direcaoSol = -luzSol.transform.forward;
        Gizmos.DrawLine(origem, origem + direcaoSol * 8f);
        Gizmos.DrawWireSphere(origem + direcaoSol * 8f, 0.6f);
    }
}