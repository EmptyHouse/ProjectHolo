using System;
using System.Collections;
using System.Collections.Generic;
using EmptyHouseGames.ProjectHolo;
using EmptyHouseGames.ProjectHolo.CharacterComponent;
using EmptyHouseGames.ProjectHolo.Physics;
using UnityEngine;
using UnityEngine.Events;

public class EHTako : EHBaseProjectile, ITickable
{
    private readonly int Anim_IsDead = Animator.StringToHash("IsDead");
    private readonly int Anim_Attack = Animator.StringToHash("Attack");
    [SerializeField]
    private FVector2 DeadLaunchVector = FVector2.One;
    private EHBoxCollider2D BoxCollider;
    private UnityAction<FHitData> OnHitAction;
    [SerializeField] private GameObject[] ReactivateObjects;
    [SerializeField] private GameObject[] DeactivateObjects;
    private EHPlayableCharacter CachedOpponent;
    [SerializeField] private float AttackRange = 1.5f;
    [SerializeField] private FHitData AttackHitData;
    [SerializeField] private FHitData DefaultHitData;
    private bool ReadyToAttack;
    private EHMovementComponentBase MovementComponent;
    private EHNinomaeIna OwningIna;

    protected override void Awake()
    {
        base.Awake();
        BoxCollider = GetComponent<EHBoxCollider2D>();
        if (DamageComponent)
        {
            DamageComponent.OnDeadEvent += OnTakoDead;
        }
        MovementComponent = GetComponent<EHMovementComponentBase>();
    }

    private void OnDisable()
    {
        foreach (GameObject Obj in ReactivateObjects) Obj.SetActive(true);
        foreach (GameObject Obj in DeactivateObjects) Obj.SetActive(false);
    }

    public override void OnLaunchProjectile(FVector2 LaunchDirection)
    {
        base.OnLaunchProjectile(LaunchDirection);
        r_Scale = new FVector2(Mathf.Sign(LaunchDirection.X), 1);
    }

    public void Tick()
    {
        EHLocalGameMode GameMode = GetGameMode<EHLocalGameMode>();
        float MaxX = GameMode.GameWorldSettings.MaxBounds;
        float MinX = GameMode.GameWorldSettings.MinBounds;
        if (r_Position.X > MaxX + DespawnBounds || r_Position.X < MinX - DespawnBounds)
        {
            OnDespawnTako();
        }

        if (r_Position.Y < -10)
        {
            OnDespawnTako();
        }

        if (!MovementComponent.r_IsInAir && CachedOpponent && Mathf.Abs(r_Position.X - CachedOpponent.r_Position.X) < AttackRange)
        {
            SetReadyToAttack();
        }
    }

    private void OnTakoDead(EHAttackComponent Instigator)
    {
        BoxCollider.enabled = false;
        FVector2 AdjustedLaunchSpeed = DeadLaunchVector;
        AdjustedLaunchSpeed.X *= Mathf.Sign(r_Position.X - Instigator.GetActorPosition().X);
        ActorPhysics.Velocity = AdjustedLaunchSpeed;
        ActorStateMachine.SetTrigger(Anim_IsDead);
    }

    public override void OnSpawned()
    {
        base.OnSpawned();
        EHPlayableCharacter Character = (EHPlayableCharacter) GetOwner();
        OwningIna = (EHNinomaeIna) Character;
        OwningIna.AddTako(this);
        if (Character)
        {
            EHBaseController Controller = Character.CharacterController.GetOpponentController();
            CachedOpponent = Controller.PossessedCharacter;
        }
        CachedAttackComponent.SetDefaultHitData(DefaultHitData);
        ReadyToAttack = false;
    }

    public override void OnDespawned()
    {
        base.OnDespawned();
        OwningIna.RemoveTako(this);
        CachedOpponent = null;
        OwningIna = null;
        if (BoxCollider) BoxCollider.enabled = true;
        ActorStateMachine.ResetTrigger(Anim_IsDead);
        ActorStateMachine.ResetTrigger(Anim_Attack);
    }

    public void SetReadyToAttack()
    {
        ReadyToAttack = true;
        ActorStateMachine.SetTrigger(Anim_Attack);
    }

    public void OnDespawnTako()
    {
        ActorStateMachine.ResetToDefault();
        EHGameInstance.Instance.SpawnPoolManager.DespawnObject(this);
    }

    public void OnStartTakoAttack()
    {
        ActorPhysics.Velocity = FVector2.Zero;
        CachedAttackComponent.SetDefaultHitData(AttackHitData);
    }
}
