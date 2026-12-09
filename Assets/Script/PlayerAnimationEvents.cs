using UnityEngine;

public class PlayerAnimationEvents : MonoBehaviour
{
    [Header("Ligação com o Cérebro")]
    public PlayerCombat scriptCombate;
    public EfeitoDeslizeGelo scriptGelo;
    public HabilidadeTentaculosKatara scriptTentaculos;

    void Awake()
    {
        if (scriptCombate == null) scriptCombate = GetComponentInParent<PlayerCombat>();
        if (scriptGelo == null) scriptGelo = GetComponentInParent<EfeitoDeslizeGelo>();
        if (scriptTentaculos == null) scriptTentaculos = GetComponentInParent<HabilidadeTentaculosKatara>();
    }

    public void AnimEvent_LigarHitbox()
    {
        if (scriptCombate != null) scriptCombate.AnimEvent_LigarHitbox();
    }

    public void AnimEvent_DesligarHitbox()
    {
        if (scriptCombate != null) scriptCombate.AnimEvent_DesligarHitbox();
    }

    public void AnimEvent_FimDoAtaque()
    {
        if (scriptCombate != null) scriptCombate.AnimEvent_FimDoAtaque();
    }

    public void AnimEvent_ImpulsoAtaque()
    {
        if (scriptCombate != null) scriptCombate.AnimEvent_ImpulsoAtaque();
    }

    public void AnimEvent_LigarAguaDireita()
    {
        if (scriptCombate != null) scriptCombate.AnimEvent_LigarAguaDireita();
    }

    public void AnimEvent_LigarAguaEsquerda()
    {
        if (scriptCombate != null) scriptCombate.AnimEvent_LigarAguaEsquerda();
    }

    public void AnimEvent_CriarBolaAgua()
    {
        if (scriptCombate != null) scriptCombate.AnimEvent_CriarBolaAgua();
    }

    public void AnimEvent_EstourarBolaAgua()
    {
        if (scriptCombate != null) scriptCombate.AnimEvent_EstourarBolaAgua();
    }

    public void LigarGeloDireito()
    {
        if (scriptGelo != null) scriptGelo.LigarGeloDireito();
    }

    public void DesligarGeloDireito()
    {
        if (scriptGelo != null) scriptGelo.DesligarGeloDireito();
    }

    public void LigarGeloEsquerdo()
    {
        if (scriptGelo != null) scriptGelo.LigarGeloEsquerdo();
    }

    public void DesligarGeloEsquerdo()
    {
        if (scriptGelo != null) scriptGelo.DesligarGeloEsquerdo();
    }

    public void AnimEvent_ConfirmarTentaculos()
    {
        if (scriptTentaculos != null) scriptTentaculos.AnimEvent_ConfirmarTentaculos();
    }

    public void AnimEvent_TentaculosAgarrar()
    {
        if (scriptTentaculos != null) scriptTentaculos.AnimEvent_TentaculosAgarrar();
    }

    public void AnimEvent_TentaculosSubir()
    {
        if (scriptTentaculos != null) scriptTentaculos.AnimEvent_TentaculosSubir();
    }

    public void AnimEvent_TentaculosBater()
    {
        if (scriptTentaculos != null) scriptTentaculos.AnimEvent_TentaculosBater();
    }

    public void AnimEvent_FimTentaculos()
    {
        if (scriptTentaculos != null) scriptTentaculos.AnimEvent_FimTentaculos();
    }
}