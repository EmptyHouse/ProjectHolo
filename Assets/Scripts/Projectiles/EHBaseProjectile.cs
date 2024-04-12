using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using EmptyHouseGames.ProjectHolo;
using UnityEngine.Serialization;

[RequireComponent (typeof(EHPhysics2D))]
[RequireComponent (typeof(EHAttackComponent))]
public class EHBaseProjectile : EHSpawnableActor
{
    private readonly int Anim_HitConfirm = Animator.StringToHash("HitConfirm");
    [System.Serializable]
    protected class ProjectileState : SpawnableActorState
    {
        public EHActor OwningActor;
    }

    public EHActor OwningActor { get { return cachedProjectileState.OwningActor; } set { cachedProjectileState.OwningActor = value; } }
    public float LaunchSpeed = 5f;
    protected EHPhysics2D CachedPhysics;
    protected EHAttackComponent CachedAttackComponent;
    private ProjectileState cachedProjectileState;
    [SerializeField]
    private bool SetDirectionOfOwner = false;
    [SerializeField] 
    protected float DespawnBounds = 1;
    [SerializeField]
    protected bool TriggerOnHitConfirm;
    [SerializeField] 
    protected bool SpawnWithinWorldBounds;

    #region monobehaviour methods
    protected override void Awake()
    {
        base.Awake();
        CachedPhysics = GetComponent<EHPhysics2D>();
        CachedAttackComponent = GetComponent<EHAttackComponent>();
        CachedAttackComponent.OnAttackEvent += OnProjectileHitTarget;
        cachedProjectileState = (ProjectileState)actorState;
        if (EHGameInstance.Instance.GameState)
        {
            EHGameInstance.Instance.GameState.OnResetRound += OnRoundReset;
        }
    }
    
    #endregion monobehaviour methods

    #region override methods
    public override void OnSpawned()
    {
        base.OnSpawned();
    }

    public override void OnDespawned()
    {
        OwningActor = null;
        base.OnDespawned();
    }

    // If the state holder is null remember to set it to its default state instead
    public override void LoadStateHolder(EHStateHolder ReloadedState)
    {
        if (ReloadedState == null)
        {
            ReloadedState = InitializeActorStateHolder();
        }
        base.LoadStateHolder(ReloadedState);
        cachedProjectileState = (ProjectileState)ReloadedState;
    }

    protected override SceneComponentState InitializeActorStateHolder()
    {
        return new ProjectileState();
    }
    #endregion override methods
    public virtual void OnProjectileHitTarget()
    {
        if (TriggerOnHitConfirm)
        {
            if (OwningActor is EHPlayableCharacter PlayableCharacter)
            {
                PlayableCharacter.ActorStateMachine.SetTrigger(Anim_HitConfirm);
            }
        }
    }

    // 
    public virtual void OnLaunchProjectile(FVector2 LaunchDirection)
    {
        CachedPhysics.Velocity = LaunchDirection * LaunchSpeed;
        if (SetDirectionOfOwner && OwningActor)
        {
            r_Scale = new FVector2(Mathf.Sign(OwningActor.r_Scale.X), r_Scale.Y);
        }
    }

    public virtual void SetOwningActor(EHActor OwningActor)
    {
        this.OwningActor = OwningActor;
    }

    public bool GetSpawnWithinBounds() => SpawnWithinWorldBounds;

    public void OnBeginDespawnProjectile()
    {
        EHGameInstance.Instance.SpawnPoolManager.DespawnObject(this);
    }

    protected virtual void OnRoundReset()
    {
        if (!IsSpawned) return;
        
        OnBeginDespawnProjectile();
    }
}
