using System.Collections;
using System.Collections.Generic;
using EmptyHouseGames.ProjectHolo;
using UnityEngine;

public class EHNinomaeIna : EHPlayableCharacter
{
    private class InaStateHolder : PlayableCharacterState
    {
        public EHInaPortal[] Portals;
        public EHTako[] Takos;
        public int CurrentTakoIndex;
        public int CurrentPortalIndex;
    }
    
    [SerializeField] private int MaxPortals = 2;
    [SerializeField] private int MaxTakos = 2;
    [SerializeField] private EHInaTentacleEffect LightTentacleEffect;
    [SerializeField] private EHInaTentacleEffect MedTentacleEffect;
    [SerializeField] private EHInaTentacleEffect EXTentacleEffect;
    [SerializeField] private EHEffect SuperAttackEffect;
    private InaStateHolder inaStateHolder;

    private EHInaPortal[] Portals;

    private EHTako[] Takos;

    private int r_CurrentTakoIndex
    {
        get => inaStateHolder.CurrentTakoIndex;
        set => inaStateHolder.CurrentTakoIndex = value;
    }

    private int r_CurrentPortalIndex
    {
        get => inaStateHolder.CurrentPortalIndex;
        set => inaStateHolder.CurrentPortalIndex = value;
    }

    protected override void Awake()
    {
        base.Awake();
        inaStateHolder = actorState as InaStateHolder;
        
        Portals = new EHInaPortal[MaxPortals];
        Takos = new EHTako[MaxTakos];
    }

    protected override SceneComponentState InitializeActorStateHolder()
    {
        return new InaStateHolder();
    }

    public void OnInaStartSpecialAttack()
    {
        EffectManagerComponent.RemoveEffectByType(EEffectType.Dash);
        ActorPhysics.Velocity = FVector2.Zero;
    }

    public void AddTako(EHTako Tako)
    {
        if (Takos[r_CurrentTakoIndex] != null)
        {
            RemoveTako(Takos[r_CurrentTakoIndex]);
        }

        Takos[r_CurrentTakoIndex++] = Tako;
        r_CurrentTakoIndex %= Takos.Length;
    }

    public void RemoveTako(EHTako Tako)
    {
        if (!Tako) return;
        for (int i = 0; i < Takos.Length; ++i)
        {
            if (Takos[i] == Tako)
            {
                r_CurrentTakoIndex = i;
                Takos[i].SetReadyToAttack();
                Takos[i] = null;
                return;
            }
        }
    }

    public void AddPortal(EHInaPortal Portal)
    {
        if (Portals[r_CurrentPortalIndex] != null)
        {
            RemovePortal(Portals[r_CurrentPortalIndex]);
        }

        Portals[r_CurrentPortalIndex++] = Portal;
        r_CurrentPortalIndex %= Portals.Length;
    }

    public void RemovePortal(EHInaPortal Portal)
    {
        if (!Portal) return;
        for (int i = 0; i < Portals.Length; ++i)
        {
            if (Portals[i] == Portal)
            {
                r_CurrentPortalIndex = i;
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
        r_CurrentPortalIndex = 0;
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

    public void OnInaTentacleAttackLight()
    {
        EHEffect TentacleAttack = Instantiate(LightTentacleEffect);
        EffectManagerComponent.ApplyEffect(TentacleAttack);
    }

    public void OnInaTentacleAttackMedium()
    {
        EHEffect TentacleAttack = Instantiate(MedTentacleEffect);
        EffectManagerComponent.ApplyEffect(TentacleAttack);
    }

    public void OnInaTentacleAttackEX()
    {
        EHEffect TentacleAttack = Instantiate(EXTentacleEffect);
        EffectManagerComponent.ApplyEffect(TentacleAttack);
    }

    public override EHStateHolder SaveStateHolder()
    {
        inaStateHolder.Portals = new EHInaPortal[MaxPortals];
        inaStateHolder.Takos = new EHTako[MaxTakos];
        for (int i = 0; i < Portals.Length; ++i)
        {
            inaStateHolder.Portals[i] = Portals[i];
        }

        for (int i = 0; i < Takos.Length; ++i)
        {
            inaStateHolder.Takos[i] = Takos[i];
        }
        return base.SaveStateHolder();
    }
}
