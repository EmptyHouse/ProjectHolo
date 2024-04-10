using System.Collections;
using System.Collections.Generic;
using EmptyHouseGames.ProjectHolo;
using UnityEngine;

public class EHNinomaeIna : EHPlayableCharacter
{
    [SerializeField]
    private int MaxPortals = 2;
    public EHInaPortal[] Portals;
    private int CurrentPortalIndex = 0;
    [SerializeField]
    private EHEffect SuperAttackEffect;

    protected override void Awake()
    {
        base.Awake();
        Portals = new EHInaPortal[MaxPortals];
        CharacterDamageComponent.OnCharacterWasHit += OnCharacterWasHit;
    }

    public void OnInaStartSpecialAttack()
    {
        EffectManagerComponent.RemoveEffectByType(EEffectType.Dash);
        ActorPhysics.Velocity = FVector2.Zero;
    }

    public void AddPortal(EHInaPortal Portal)
    {
        if (Portals[CurrentPortalIndex] != null)
        {
            RemovePortal(Portals[CurrentPortalIndex]);
        }

        Portals[CurrentPortalIndex++] = Portal;
        CurrentPortalIndex %= Portals.Length;
    }

    public void RemovePortal(EHInaPortal Portal)
    {
        if (!Portal) return;
        for (int i = 0; i < Portals.Length; ++i)
        {
            if (Portals[i] == Portal)
            {
                CurrentPortalIndex = i;
                Portals[i].BeginDestroyPortal();
                Portals[i] = null;
                return;
            }
        }
    }

    public void OnExplodeAllPortals()
    {
        for (int i = 0; i < Portals.Length; ++i)
        {
            Portals[i]?.BeginExplodePortal();
            Portals[i] = null;
        }
        CurrentPortalIndex = 0;
    }

    private void OnCharacterWasHit(FHitData HitData)
    {
        // EHEffect Effect = EffectManagerComponent.GetFirstEffectOfType(EEffectType.HitStun);
        // if (!Effect) return;
        // EHHitstunEffect HitstunEffect = (EHHitstunEffect)Effect;
        // if (HitstunEffect.WasBlocked) return;
        //
        // foreach (EHInaPortal Portal in Portals)
        // {
        //     RemovePortal(Portal);
        // }
    }

    public void OnBeginInaSuper()
    {
        EHPlayerState PlayerState = CharacterController.PlayerState;
        if (PlayerState)
        {
            {
                if (!PlayerState.AttemptUseMeter(2))
                {
                    Debug.LogWarning("Not Enough Meter to consume. How did you make it here");
                    return;
                }
            }
        }

        EHEffect SuperAttack = Instantiate(SuperAttackEffect);
        EffectManagerComponent.ApplyEffect(SuperAttack);
        ActorPhysics.Velocity = FVector2.Zero;
    }
}
