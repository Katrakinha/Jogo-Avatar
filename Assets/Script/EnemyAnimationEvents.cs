using UnityEngine;

public class EnemyAnimationEvents : MonoBehaviour
{
    [Header("Ligação com o Cérebro")]
    public UniversalEnemy scriptInimigo;

    void Awake()
    {
        if (scriptInimigo == null)
        {
            scriptInimigo = GetComponentInParent<UniversalEnemy>();
        }
    }

    public void AnimEvent_LigarHitbox()
    {
        if (scriptInimigo != null) scriptInimigo.AnimEvent_LigarHitbox();
    }

    public void AnimEvent_DesligarHitbox()
    {
        if (scriptInimigo != null) scriptInimigo.AnimEvent_DesligarHitbox();
    }

    public void AnimEvent_AtirarProjetil()
    {
        if (scriptInimigo != null) scriptInimigo.AnimEvent_AtirarProjetil();
    }

    public void AnimEvent_FimDoAtaque()
    {
        if (scriptInimigo != null) scriptInimigo.AnimEvent_FimDoAtaque();
    }

    public void AnimEvent_IniciarSalto()
    {
        if (scriptInimigo != null) scriptInimigo.AnimEvent_IniciarSalto();
    }

    public void AnimEvent_FimDoJumpAttack()
    {
        if (scriptInimigo != null) scriptInimigo.AnimEvent_FimDoJumpAttack();
    }
}