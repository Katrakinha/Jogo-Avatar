using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

[Serializable]
public class MusicaPorCena
{
    public string nomeCena;
    public AudioClip musica;
    [Range(0f, 1f)] public float volumeFaixa = 1f;
    public bool emLoop = true;
}

public class MusicController : MonoBehaviour
{
    public static MusicController Instancia { get; private set; }

    [Header("Musicas por Cena")]
    [SerializeField] private List<MusicaPorCena> musicasPorCena = new List<MusicaPorCena>();
    [SerializeField] private bool pararSeCenaNaoTiverMusica = false;

    [Header("Volume e Transicao")]
    [SerializeField, Range(0f, 1f)] private float volumeGeral = 0.6f;
    [SerializeField] private bool fazerFadeEntradaAoIniciar = true;
    [SerializeField, Min(0f)] private float duracaoFadeEntrada = 1.2f;
    [SerializeField, Min(0f)] private float duracaoTransicao = 1.5f;
    [SerializeField] private bool usarCrossfade = true;

    [Header("AudioSources (Opcional - Cria Sozinho se Vazio)")]
    [SerializeField] private AudioSource fonteA;
    [SerializeField] private AudioSource fonteB;

    private AudioSource fonteAtiva;
    private AudioSource fonteReserva;
    private float volumeFaixaAtual = 1f;
    private Coroutine rotinaTransicao;
    private bool musicaInicialDisparada;

    public float VolumeGeral => volumeGeral;

    private void Awake()
    {
        if (Instancia != null && Instancia != this)
        {
            Destroy(gameObject);
            return;
        }

        Instancia = this;
        transform.SetParent(null);
        DontDestroyOnLoad(gameObject);

        GarantirAudioSources();
        SceneManager.sceneLoaded += AoCarregarCena;
    }

    private void Start()
    {
        if (!musicaInicialDisparada)
        {
            musicaInicialDisparada = true;
            float duracao = fazerFadeEntradaAoIniciar ? duracaoFadeEntrada : 0f;
            AplicarMusicaDaCena(SceneManager.GetActiveScene().name, duracao);
        }
    }

    private void OnValidate()
    {
        if (Application.isPlaying && fonteAtiva != null && rotinaTransicao == null)
        {
            fonteAtiva.volume = volumeGeral * volumeFaixaAtual;
        }
    }

    private void OnDestroy()
    {
        if (Instancia == this)
        {
            SceneManager.sceneLoaded -= AoCarregarCena;
            Instancia = null;
        }
    }

    public void DefinirVolumeGeral(float novoVolume)
    {
        volumeGeral = Mathf.Clamp01(novoVolume);
        if (fonteAtiva != null && rotinaTransicao == null)
        {
            fonteAtiva.volume = volumeGeral * volumeFaixaAtual;
        }
    }

    public void TocarMusica(AudioClip novaMusica, float volumeFaixa = 1f, bool emLoop = true, float duracaoOverride = -1f)
    {
        if (novaMusica == null) return;

        GarantirAudioSources();
        float volumeFaixaLimpo = Mathf.Clamp01(volumeFaixa);

        if (fonteAtiva.clip == novaMusica && fonteAtiva.isPlaying)
        {
            volumeFaixaAtual = volumeFaixaLimpo;
            fonteAtiva.loop = emLoop;
            if (rotinaTransicao == null)
            {
                fonteAtiva.volume = volumeGeral * volumeFaixaAtual;
            }
            return;
        }

        float duracao = duracaoOverride >= 0f ? duracaoOverride : duracaoTransicao;
        IniciarCorrotinaTransicao(RotinaTransicionarMusica(novaMusica, volumeFaixaLimpo, emLoop, duracao));
    }

    public void PararMusica(float duracaoOverride = -1f)
    {
        if (fonteAtiva == null) return;

        float duracao = duracaoOverride >= 0f ? duracaoOverride : duracaoTransicao;
        IniciarCorrotinaTransicao(RotinaPararMusica(duracao));
    }

    private void AoCarregarCena(Scene cena, LoadSceneMode modo)
    {
        float duracao = !musicaInicialDisparada
            ? (fazerFadeEntradaAoIniciar ? duracaoFadeEntrada : 0f)
            : duracaoTransicao;

        musicaInicialDisparada = true;
        AplicarMusicaDaCena(cena.name, duracao);
    }

    private void AplicarMusicaDaCena(string nomeCena, float duracao)
    {
        MusicaPorCena entrada = EncontrarMusicaParaCena(nomeCena);

        if (entrada != null && entrada.musica != null)
        {
            TocarMusica(entrada.musica, entrada.volumeFaixa, entrada.emLoop, duracao);
        }
        else if (pararSeCenaNaoTiverMusica)
        {
            PararMusica(duracao);
        }
    }

    private MusicaPorCena EncontrarMusicaParaCena(string nomeCena)
    {
        if (musicasPorCena == null || string.IsNullOrWhiteSpace(nomeCena)) return null;

        string alvo = nomeCena.Trim();
        for (int i = 0; i < musicasPorCena.Count; i++)
        {
            MusicaPorCena item = musicasPorCena[i];
            if (item == null || string.IsNullOrWhiteSpace(item.nomeCena)) continue;

            if (string.Equals(item.nomeCena.Trim(), alvo, StringComparison.OrdinalIgnoreCase))
            {
                return item;
            }
        }

        return null;
    }

    private void GarantirAudioSources()
    {
        if (fonteA == null)
        {
            fonteA = gameObject.AddComponent<AudioSource>();
        }

        if (fonteB == null)
        {
            fonteB = gameObject.AddComponent<AudioSource>();
        }

        ConfigurarAudioSource(fonteA);
        ConfigurarAudioSource(fonteB);

        if (fonteAtiva == null)
        {
            fonteAtiva = fonteA;
            fonteReserva = fonteB;
        }
    }

    private void ConfigurarAudioSource(AudioSource fonte)
    {
        fonte.playOnAwake = false;
        fonte.spatialBlend = 0f;
        fonte.ignoreListenerPause = false;
    }

    private void IniciarCorrotinaTransicao(IEnumerator rotina)
    {
        if (rotinaTransicao != null)
        {
            StopCoroutine(rotinaTransicao);
        }

        rotinaTransicao = StartCoroutine(rotina);
    }

    private IEnumerator RotinaTransicionarMusica(AudioClip novaMusica, float novaVolumeFaixa, bool emLoop, float duracao)
    {
        if (duracao <= 0f)
        {
            fonteReserva.Stop();
            fonteReserva.volume = 0f;
            fonteReserva.clip = null;

            fonteAtiva.Stop();
            fonteAtiva.clip = novaMusica;
            fonteAtiva.loop = emLoop;
            volumeFaixaAtual = novaVolumeFaixa;
            fonteAtiva.volume = volumeGeral * volumeFaixaAtual;
            fonteAtiva.Play();

            rotinaTransicao = null;
            yield break;
        }

        if (!fonteAtiva.isPlaying)
        {
            fonteAtiva.clip = novaMusica;
            fonteAtiva.loop = emLoop;
            fonteAtiva.volume = 0f;
            volumeFaixaAtual = novaVolumeFaixa;
            fonteAtiva.Play();

            float tempo = 0f;
            while (tempo < duracao)
            {
                tempo += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(tempo / duracao);
                fonteAtiva.volume = Mathf.Lerp(0f, volumeGeral * volumeFaixaAtual, t);
                yield return null;
            }

            fonteAtiva.volume = volumeGeral * volumeFaixaAtual;
            rotinaTransicao = null;
            yield break;
        }

        if (usarCrossfade)
        {
            fonteReserva.Stop();
            fonteReserva.clip = novaMusica;
            fonteReserva.loop = emLoop;
            fonteReserva.volume = 0f;
            fonteReserva.Play();

            float volumeSaidaInicial = fonteAtiva.volume;
            float tempo = 0f;

            while (tempo < duracao)
            {
                tempo += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(tempo / duracao);
                fonteAtiva.volume = Mathf.Lerp(volumeSaidaInicial, 0f, t);
                fonteReserva.volume = Mathf.Lerp(0f, volumeGeral * novaVolumeFaixa, t);
                yield return null;
            }

            fonteAtiva.Stop();
            fonteAtiva.volume = 0f;
            fonteAtiva.clip = null;

            AudioSource antiga = fonteAtiva;
            fonteAtiva = fonteReserva;
            fonteReserva = antiga;

            volumeFaixaAtual = novaVolumeFaixa;
            fonteAtiva.volume = volumeGeral * volumeFaixaAtual;
        }
        else
        {
            float metade = Mathf.Max(0.05f, duracao * 0.5f);
            float volumeSaidaInicial = fonteAtiva.volume;
            float tempo = 0f;

            while (tempo < metade)
            {
                tempo += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(tempo / metade);
                fonteAtiva.volume = Mathf.Lerp(volumeSaidaInicial, 0f, t);
                yield return null;
            }

            fonteAtiva.Stop();
            fonteAtiva.clip = novaMusica;
            fonteAtiva.loop = emLoop;
            fonteAtiva.volume = 0f;
            volumeFaixaAtual = novaVolumeFaixa;
            fonteAtiva.Play();

            tempo = 0f;
            while (tempo < metade)
            {
                tempo += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(tempo / metade);
                fonteAtiva.volume = Mathf.Lerp(0f, volumeGeral * volumeFaixaAtual, t);
                yield return null;
            }

            fonteAtiva.volume = volumeGeral * volumeFaixaAtual;
        }

        rotinaTransicao = null;
    }

    private IEnumerator RotinaPararMusica(float duracao)
    {
        if (duracao <= 0f)
        {
            fonteAtiva.Stop();
            fonteAtiva.volume = 0f;
            fonteAtiva.clip = null;
            fonteReserva.Stop();
            fonteReserva.volume = 0f;
            fonteReserva.clip = null;
            rotinaTransicao = null;
            yield break;
        }

        float volumeInicialA = fonteAtiva.volume;
        float volumeInicialB = fonteReserva.volume;
        float tempo = 0f;

        while (tempo < duracao)
        {
            tempo += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(tempo / duracao);
            fonteAtiva.volume = Mathf.Lerp(volumeInicialA, 0f, t);
            fonteReserva.volume = Mathf.Lerp(volumeInicialB, 0f, t);
            yield return null;
        }

        fonteAtiva.Stop();
        fonteAtiva.volume = 0f;
        fonteAtiva.clip = null;
        fonteReserva.Stop();
        fonteReserva.volume = 0f;
        fonteReserva.clip = null;
        rotinaTransicao = null;
    }
}