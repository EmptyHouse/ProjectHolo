using System.Collections;
using System.Collections.Generic;
using EmptyHouseGames.ProjectHolo;
using UnityEngine;

public class EHKiaraFireBall : EHBaseProjectile, ITickable
{
    private class KiaraFireBallStateHolder : SpawnableStateHolder
    {
        public int CurrentHits;
        public int FramesRemaining;
        public FVector2 CachedVelocity;
    }
    
    private readonly int Anim_DestroyFireBall = Animator.StringToHash("Destroy");
    [SerializeField] private int MaxHits;
    [SerializeField] private int DelayBetweenHits;
    [SerializeField] private EHHitbox[] Hitboxes;

    private KiaraFireBallStateHolder kiaraFireBallStateHolder;

    private int r_CurrentHits
    {
        get => kiaraFireBallStateHolder.CurrentHits;
        set => kiaraFireBallStateHolder.CurrentHits = value;
    }
    private int r_FramesRemaining
    {
        get => kiaraFireBallStateHolder.FramesRemaining;
        set => kiaraFireBallStateHolder.FramesRemaining = value;
    }

    private FVector2 r_CachedVelocity
    {
        get => kiaraFireBallStateHolder.CachedVelocity;
        set => kiaraFireBallStateHolder.CachedVelocity = value;
    }
    
    protected override void Awake()
    {
        base.Awake();
        CachedAttackComponent.r_OnAttackEvent += OnFireballWasHit;
        kiaraFireBallStateHolder = actorStateHolder as KiaraFireBallStateHolder;
    }

    protected override SceneComponentState InitializeActorStateHolder()
    {
        return new KiaraFireBallStateHolder();
    }

    public void Tick()
    {
        if (CheckOutsideWorldBounds())
        {
            OnDespawnFireball();
            return;
        }

        if (r_FramesRemaining > 0)
        {
            r_FramesRemaining--;
            if (r_FramesRemaining <= 0)
            {
                SetHitboxesActive(true);
                ActorPhysics.r_Velocity = r_CachedVelocity;
            }
        }
    }

    public override void OnSpawned()
    {
        base.OnSpawned();
        DamageComponent.r_OnHealthUpdatedEvent += OnHealthUpdatedEvent;
        SetHitboxesActive(true);
        r_FramesRemaining = 0;
        r_CurrentHits = 0;
        AudioActorComponent.PlayAudioClipById("burn");
    }

    private void OnHealthUpdatedEvent(FHitData Arg0)
    {
        OnFireballWasHit();
    }

    public override void OnDespawned()
    {
        base.OnDespawned();
        DamageComponent.r_OnHealthUpdatedEvent -= OnHealthUpdatedEvent;
    }

    public void OnDespawnFireball()
    {
        ActorStateMachine.ResetToDefault();
        EHGameInstance.Instance.SpawnPoolManager.DespawnObject(this);;
    }

    private void OnFireballWasHit()
    {
        ++r_CurrentHits;
        if (r_CurrentHits >= MaxHits)
        {
            StartFireBallDestroy();
            return;
        }

        SetHitboxesActive(false);
        ActorPhysics.r_Velocity = FVector2.Zero;
        r_FramesRemaining = DelayBetweenHits;
    }

    public override void OnLaunchProjectile(FVector2 LaunchDirection)
    {
        base.OnLaunchProjectile(LaunchDirection);
        r_CachedVelocity = ActorPhysics.r_Velocity;
    }

    private void StartFireBallDestroy()
    {
        ActorStateMachine.SetTrigger(Anim_DestroyFireBall);
        ActorPhysics.r_Velocity = FVector2.Zero;
        SetHitboxesActive(false);
    }

    private void OnHitboxEntered(EHHitbox OurHitbox, EHHitbox OtherHitbox)
    {
        if (OtherHitbox.HitboxType == EHHitbox.EHitboxType.Hitbox)
        {
            OnFireballWasHit();
        }
    }

    private void SetHitboxesActive(bool Active)
    {
        foreach (EHHitbox Hitbox in Hitboxes)
        {
            Hitbox.gameObject.SetActive(Active);
        }
    }

    public override void LoadStateHolder(EHStateHolder ReloadedState)
    {
        base.LoadStateHolder(ReloadedState);
        kiaraFireBallStateHolder = ReloadedState as KiaraFireBallStateHolder;
    }
}
