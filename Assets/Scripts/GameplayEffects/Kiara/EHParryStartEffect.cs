using System.Collections;
using System.Collections.Generic;
using EmptyHouseGames.ProjectHolo;
using UnityEngine;

[CreateAssetMenu(fileName = "ParryStartEffect", menuName = "GameplayEffects/ParryStartEffect", order = 1)]
public class EHParryStartEffect : EHEffect
{
    [SerializeField] private float CachedGravityScale;
    [SerializeField] private float GravityScale;

    private EHPhysics2D CachedActorPhysics;
    private EHStateMachine CachedStateMachine;
    private int CachedStateId;
    
    
    public override void OnBeginEffect()
    {
        base.OnBeginEffect();
        EffectManagerComponent.RemoveEffectByType(EEffectType.Dash);
        CachedStateMachine = EffectManagerComponent.GetAssociatedActor().ActorStateMachine;
        CachedStateId = CachedStateMachine.GetCurrentAnimationId();
        CachedStateMachine.GetStateById(CachedStateId).OnStateExitDel += OnParryStateExit;
        CachedActorPhysics = EffectManagerComponent.GetAssociatedActor().ActorPhysics;
        
        if (CachedActorPhysics)
        {
            CachedActorPhysics.Velocity = FVector2.Zero;
            CachedGravityScale = CachedActorPhysics.GravityScale;
            CachedActorPhysics.GravityScale = GravityScale * CachedActorPhysics.GravityScale;
        }
    }
    
    public override void OnEndEffect()
    {
        base.OnEndEffect();
        CachedActorPhysics.GravityScale = CachedGravityScale;
        CachedStateMachine.GetStateById(CachedStateId).OnStateExitDel -= OnParryStateExit;
    }

    private void OnParryStateExit()
    {
        r_ReadyToRemove = true;
    }
}
