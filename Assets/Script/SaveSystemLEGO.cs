using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

[Serializable]
public class DadosSlotLEGO
{
    public int indiceSlot;
    public bool ocupado;
    public string nomeCenaAtual = "";
    public string nomeFaseAtual = "Estrada do Avatar";
    public string ultimoCheckpointId = "0";
    public int porcentagemConclusao;
    public int totalEtapasFase = 3;
    public int totalCoracoesFase = 4;
    public List<string> cilindrosConcluidos = new List<string>();
    public List<string> coracoesColetados = new List<string>();
    public List<int> mecanicasLiberadas = new List<int>();
    public string dataUltimaAtualizacao = "";

    public int QuantidadeCoracoesColetados => coracoesColetados != null ? coracoesColetados.Count : 0;
}

public static class SaveSystemLEGO
{
    public const int TotalSlots = 4;
    private const string PrefSlotAtivo = "LEGO_Avatar_SlotAtivo";

    private static int slotAtivo = -1;
    private static readonly DadosSlotLEGO[] cacheSlots = new DadosSlotLEGO[TotalSlots];

    public static int SlotAtivo
    {
        get
        {
            if (slotAtivo < 0)
            {
                slotAtivo = Mathf.Clamp(PlayerPrefs.GetInt(PrefSlotAtivo, 0), 0, TotalSlots - 1);
            }
            return slotAtivo;
        }
    }

    public static void SelecionarSlot(int indiceSlot)
    {
        slotAtivo = Mathf.Clamp(indiceSlot, 0, TotalSlots - 1);
        PlayerPrefs.SetInt(PrefSlotAtivo, slotAtivo);
        PlayerPrefs.Save();
    }

    public static DadosSlotLEGO ObterSlot(int indiceSlot)
    {
        int idx = Mathf.Clamp(indiceSlot, 0, TotalSlots - 1);
        if (cacheSlots[idx] == null)
        {
            cacheSlots[idx] = CarregarSlotDoDisco(idx);
        }

        GarantirListasInicializadas(cacheSlots[idx], idx);
        return cacheSlots[idx];
    }

    public static DadosSlotLEGO ObterSlotAtivo()
    {
        return ObterSlot(SlotAtivo);
    }

    public static DadosSlotLEGO[] ObterTodosOsSlots()
    {
        DadosSlotLEGO[] resultado = new DadosSlotLEGO[TotalSlots];
        for (int i = 0; i < TotalSlots; i++)
        {
            resultado[i] = ObterSlot(i);
        }
        return resultado;
    }

    public static void PrepararNovoJogoNoSlot(int indiceSlot, string nomeCenaInicial, string nomeFaseInicial, int totalCoracoes = 4)
    {
        int idx = Mathf.Clamp(indiceSlot, 0, TotalSlots - 1);
        SelecionarSlot(idx);

        DadosSlotLEGO novoSlot = CriarSlotVazio(idx);
        novoSlot.ocupado = true;
        novoSlot.nomeCenaAtual = nomeCenaInicial;
        novoSlot.nomeFaseAtual = nomeFaseInicial;
        novoSlot.ultimoCheckpointId = "0";
        novoSlot.totalCoracoesFase = Mathf.Max(1, totalCoracoes);
        novoSlot.dataUltimaAtualizacao = DateTime.Now.ToString("dd/MM/yyyy HH:mm");

        cacheSlots[idx] = novoSlot;
        GravarSlotNoDisco(novoSlot);
    }

    public static void SalvarCheckpoint(string nomeCena, string nomeFase, string checkpointId, int totalCoracoes = 4)
    {
        DadosSlotLEGO slot = ObterSlotAtivo();
        slot.ocupado = true;
        slot.nomeCenaAtual = nomeCena;
        if (!string.IsNullOrWhiteSpace(nomeFase))
        {
            slot.nomeFaseAtual = nomeFase;
        }
        slot.ultimoCheckpointId = checkpointId;
        slot.totalCoracoesFase = Mathf.Max(1, totalCoracoes);
        RecalcularPorcentagem(slot);
        slot.dataUltimaAtualizacao = DateTime.Now.ToString("dd/MM/yyyy HH:mm");

        GravarSlotNoDisco(slot);
    }

    public static void RegistrarCilindroConcluido(string idCilindro, int totalEtapasPara100 = 3)
    {
        if (string.IsNullOrWhiteSpace(idCilindro)) return;

        DadosSlotLEGO slot = ObterSlotAtivo();
        slot.ocupado = true;
        slot.totalEtapasFase = Mathf.Max(1, totalEtapasPara100);

        string idLimpo = idCilindro.Trim();
        if (!ListaContemIgnorandoCase(slot.cilindrosConcluidos, idLimpo))
        {
            slot.cilindrosConcluidos.Add(idLimpo);
        }

        RecalcularPorcentagem(slot);
        slot.dataUltimaAtualizacao = DateTime.Now.ToString("dd/MM/yyyy HH:mm");
        GravarSlotNoDisco(slot);
    }

    public static void RegistrarCoracaoColetado(string idCoracao, int totalCoracoes = 4)
    {
        if (string.IsNullOrWhiteSpace(idCoracao)) return;

        DadosSlotLEGO slot = ObterSlotAtivo();
        slot.ocupado = true;
        slot.totalCoracoesFase = Mathf.Max(1, totalCoracoes);

        string idLimpo = idCoracao.Trim();
        if (!ListaContemIgnorandoCase(slot.coracoesColetados, idLimpo))
        {
            slot.coracoesColetados.Add(idLimpo);
        }

        RecalcularPorcentagem(slot);
        slot.dataUltimaAtualizacao = DateTime.Now.ToString("dd/MM/yyyy HH:mm");
        GravarSlotNoDisco(slot);
    }

    public static void RegistrarMecanicaLiberada(MecanicaJogo mecanica)
    {
        DadosSlotLEGO slot = ObterSlotAtivo();
        slot.ocupado = true;

        int codigo = (int)mecanica;
        if (!slot.mecanicasLiberadas.Contains(codigo))
        {
            slot.mecanicasLiberadas.Add(codigo);
            slot.dataUltimaAtualizacao = DateTime.Now.ToString("dd/MM/yyyy HH:mm");
            GravarSlotNoDisco(slot);
        }
    }

    public static bool CilindroJaConcluido(string idCilindro)
    {
        if (string.IsNullOrWhiteSpace(idCilindro)) return false;

        DadosSlotLEGO slot = ObterSlotAtivo();
        if (slot == null || !slot.ocupado) return false;

        return ListaContemIgnorandoCase(slot.cilindrosConcluidos, idCilindro.Trim());
    }

    public static bool CoracaoJaColetado(string idCoracao)
    {
        if (string.IsNullOrWhiteSpace(idCoracao)) return false;

        DadosSlotLEGO slot = ObterSlotAtivo();
        if (slot == null || !slot.ocupado) return false;

        return ListaContemIgnorandoCase(slot.coracoesColetados, idCoracao.Trim());
    }

    public static void ApagarSlot(int indiceSlot)
    {
        int idx = Mathf.Clamp(indiceSlot, 0, TotalSlots - 1);
        string caminho = ObterCaminhoArquivoSlot(idx);

        if (File.Exists(caminho))
        {
            File.Delete(caminho);
        }

        cacheSlots[idx] = CriarSlotVazio(idx);
    }

    public static void ApagarSlotAtivo()
    {
        ApagarSlot(SlotAtivo);
    }

    private static void RecalcularPorcentagem(DadosSlotLEGO slot)
    {
        int etapasMax = Mathf.Max(1, slot.totalEtapasFase);
        int coracoesMax = Mathf.Max(1, slot.totalCoracoesFase);

        int etapasFeitas = Mathf.Clamp(slot.cilindrosConcluidos.Count, 0, etapasMax);
        int coracoesFeitos = Mathf.Clamp(slot.coracoesColetados.Count, 0, coracoesMax);

        float fracao = (float)(etapasFeitas + coracoesFeitos) / (etapasMax + coracoesMax);
        slot.porcentagemConclusao = Mathf.Clamp(Mathf.RoundToInt(fracao * 100f), 0, 100);
    }

    private static bool ListaContemIgnorandoCase(List<string> lista, string valor)
    {
        if (lista == null) return false;

        for (int i = 0; i < lista.Count; i++)
        {
            if (string.Equals(lista[i], valor, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }
        return false;
    }

    private static DadosSlotLEGO CarregarSlotDoDisco(int idx)
    {
        string caminho = ObterCaminhoArquivoSlot(idx);
        if (!File.Exists(caminho))
        {
            return CriarSlotVazio(idx);
        }

        try
        {
            string json = File.ReadAllText(caminho);
            DadosSlotLEGO carregado = JsonUtility.FromJson<DadosSlotLEGO>(json);
            if (carregado == null)
            {
                return CriarSlotVazio(idx);
            }

            GarantirListasInicializadas(carregado, idx);
            return carregado;
        }
        catch (Exception)
        {
            return CriarSlotVazio(idx);
        }
    }

    private static void GravarSlotNoDisco(DadosSlotLEGO slot)
    {
        if (slot == null) return;

        string caminho = ObterCaminhoArquivoSlot(slot.indiceSlot);
        string json = JsonUtility.ToJson(slot, true);
        File.WriteAllText(caminho, json);
    }

    private static DadosSlotLEGO CriarSlotVazio(int idx)
    {
        return new DadosSlotLEGO
        {
            indiceSlot = idx,
            ocupado = false,
            nomeCenaAtual = "",
            nomeFaseAtual = "Estrada do Avatar",
            ultimoCheckpointId = "0",
            porcentagemConclusao = 0,
            totalEtapasFase = 3,
            totalCoracoesFase = 4,
            cilindrosConcluidos = new List<string>(),
            coracoesColetados = new List<string>(),
            mecanicasLiberadas = new List<int>(),
            dataUltimaAtualizacao = ""
        };
    }

    private static void GarantirListasInicializadas(DadosSlotLEGO slot, int idx)
    {
        slot.indiceSlot = idx;
        if (slot.cilindrosConcluidos == null) slot.cilindrosConcluidos = new List<string>();
        if (slot.coracoesColetados == null) slot.coracoesColetados = new List<string>();
        if (slot.mecanicasLiberadas == null) slot.mecanicasLiberadas = new List<int>();
        if (slot.totalEtapasFase <= 0) slot.totalEtapasFase = 3;
        if (slot.totalCoracoesFase <= 0) slot.totalCoracoesFase = 4;
    }

    private static string ObterCaminhoArquivoSlot(int idx)
    {
        return Path.Combine(Application.persistentDataPath, "save_lego_slot_" + idx + ".json");
    }
}