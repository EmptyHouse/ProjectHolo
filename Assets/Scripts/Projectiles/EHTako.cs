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
    [SerializeField]
    private FVector2 DeadLaunchVector = FVector2.One;
    private EHBoxCollider2D BoxCollider;
    private UnityAction<FHitData> OnHitAction;
    [SerializeField] private GameObject[] ReactivateObjects;
    [SerializeField] private GameObject[] DeactivateObjects;

    protected override void Awake()
    {
        base.Awake();
        BoxCollider = GetComponent<EHBoxCollider2D>();
        if (DamageComponent)
        {
            DamageComponent.OnDeadEvent += OnTakoDead;
        }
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
            ActorStateMachine.ResetToDefault();
            EHGameInstance.Instance.SpawnPoolManager.DespawnObject(this);
        }

        if (r_Position.Y < -10)
        {
            ActorStateMachine.ResetToDefault();
            EHGameInstance.Instance.SpawnPoolManager.DespawnObject(this);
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

    public override void OnDespawned()
    {
        base.OnDespawned();
        if (BoxCollider) BoxCollider.enabled = true;
        ActorStateMachine.ResetTrigger(Anim_IsDead);
    }
}
