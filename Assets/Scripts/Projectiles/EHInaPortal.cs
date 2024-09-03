using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class EHInaPortal : EHBaseProjectile, ITickable
{
    private readonly int Anim_DestroyPortal = Animator.StringToHash("Destroy");
    private readonly int Anim_ExplodePortal = Animator.StringToHash("Explode");

    [SerializeField]
    private FHitData IdleHitData;
    [SerializeField]
    private FHitData ExplodeHitData;
    [SerializeField]
    private float RotationSpeed;
    private float SpriteRotation;
    private bool IsArmed;
    private EHNinomaeIna OwningIna;

    protected override void Awake()
    {
        base.Awake();
        CachedAttackComponent.OnAttackEvent += OnPortalAttack;
    }

    public void Tick()
    {
        if (!IsArmed) return;
        SpriteRotation += RotationSpeed * ActorDeltaTime;
        SpriteComponent.transform.localRotation = Quaternion.Euler(0, 0, SpriteRotation);
    }

    public override void OnSpawned()
    {
        base.OnSpawned();
        IsArmed = true;
        SpriteRotation = 0;
        CachedAttackComponent.SetDefaultHitData(IdleHitData);
        ActorStateMachine.ResetTrigger(Anim_DestroyPortal);
        ActorStateMachine.ResetTrigger(Anim_ExplodePortal);
        if (GetOwner() is EHNinomaeIna Ina)
        {
            OwningIna = Ina;
            OwningIna.AddPortal(this);
            OwningIna.CharacterDamageComponent.OnCharacterWasHit += OnInaWasHitEvent;
        }
    }

    public override void OnDespawned()
    {
        base.OnDespawned();
        SpriteComponent.gameObject.SetActive(true);
        OwningIna?.RemovePortal(this);
        OwningIna.CharacterDamageComponent.OnCharacterWasHit -= OnInaWasHitEvent;
        OwningIna = null;
    }

    public override void SetOwner(EHActor OwningActor)
    {
        base.SetOwner(OwningActor);
    }

    public void BeginDestroyPortal()
    {
        ActorStateMachine.SetTrigger(Anim_DestroyPortal);
        IsArmed = false;
    }

    public void BeginExplodePortal()
    {
        ActorStateMachine.SetTrigger(Anim_ExplodePortal);
        CachedAttackComponent.SetDefaultHitData(ExplodeHitData);
        IsArmed = false;
    }

    public void OnDespawnPortal()
    {
        EHGameInstance.Instance.SpawnPoolManager.DespawnObject(this);
    }

    private void OnPortalAttack()
    {
        if (OwningIna) OwningIna.RemovePortal(this);
    }

    private void OnInaWasHitEvent(FHitData HitData)
    {
        if (!OwningIna) return;
        EHHitstunEffect HitstunEffect =
            (EHHitstunEffect) OwningIna.EffectManagerComponent.GetFirstEffectOfType(EEffectType.HitStun);
        if (!HitstunEffect || HitstunEffect.WasBlocked) return;
        OwningIna.RemovePortal(this);
    }

    public override float GetActorAttackDirection()
    {
        return -OwningIna.r_Position.X + r_Position.X;
    }
}
