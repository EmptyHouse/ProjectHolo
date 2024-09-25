using System.Collections;
using System.Collections.Generic;
using EmptyHouseGames.ProjectHolo;
using UnityEngine;

public class EHKiaraFireBall : EHBaseProjectile, ITickable
{
    private readonly int Anim_DestroyFireBall = Animator.StringToHash("Destroy");
    [SerializeField] private int MaxHits;
    [SerializeField] private int DelayBetweenHits;
    [SerializeField] private EHHitbox Hitbox;
    private int CurrentHits;
    private int FramesRemaining;
    private FVector2 CachedVelocity;
    
    protected override void Awake()
    {
        base.Awake();
        CachedAttackComponent.OnAttackEvent += OnFireballWasHit;
    }

    public void Tick()
    {
        if (CheckOutsideWorldBounds())
        {
            OnDespawnFireball();
            return;
        }

        if (FramesRemaining > 0)
        {
            FramesRemaining--;
            if (FramesRemaining <= 0)
            {
                Hitbox.gameObject.SetActive(true);
                ActorPhysics.Velocity = CachedVelocity;
            }
        }
    }

    public override void OnSpawned()
    {
        base.OnSpawned();
        DamageComponent.OnHealthUpdatedEvent += OnHealthUpdatedEvent;
        Hitbox.gameObject.SetActive(true);
        FramesRemaining = 0;
        CurrentHits = 0;
    }

    private void OnHealthUpdatedEvent(FHitData Arg0)
    {
        OnFireballWasHit();
    }

    public override void OnDespawned()
    {
        base.OnDespawned();
        DamageComponent.OnHealthUpdatedEvent -= OnHealthUpdatedEvent;
    }

    public void OnDespawnFireball()
    {
        ActorStateMachine.ResetToDefault();
        EHGameInstance.Instance.SpawnPoolManager.DespawnObject(this);;
    }

    private void OnFireballWasHit()
    {
        ++CurrentHits;
        if (CurrentHits >= MaxHits)
        {
            StartFireBallDestroy();
            return;
        }

        Hitbox.gameObject.SetActive(false);
        ActorPhysics.Velocity = FVector2.Zero;
        FramesRemaining = DelayBetweenHits;
    }

    public override void OnLaunchProjectile(FVector2 LaunchDirection)
    {
        base.OnLaunchProjectile(LaunchDirection);
        CachedVelocity = ActorPhysics.Velocity;
    }

    private void StartFireBallDestroy()
    {
        ActorStateMachine.SetTrigger(Anim_DestroyFireBall);
        ActorPhysics.Velocity = FVector2.Zero;
    }

    private void OnHitboxEntered(EHHitbox OurHitbox, EHHitbox OtherHitbox)
    {
        if (OtherHitbox.HitboxType == EHHitbox.EHitboxType.Hitbox)
        {
            OnFireballWasHit();
        }
    }
}
