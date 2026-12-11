using EmptyHouseGames.ProjectHolo.CharacterComponent;
using EmptyHouseGames.ProjectHolo.Physics;
using EmptyHouseGames.ProjectHolo.Characters;
using EmptyHouseGames.ProjectHolo.Controllers;
using EmptyHouseGames.ProjectHolo.DataTables;
using EmptyHouseGames.ProjectHolo.Managers;

using UnityEngine;
using EmptyHouseGames.ProjectHolo.Network;

namespace EmptyHouseGames.ProjectHolo.Projectiles
{
    public class EHTako : EHBaseProjectile, ITickable
{
    private class TakoStateHolder : ActorStateHolder
    {
        public bool ReadyToAttack;
        public EHNinomaeIna OwningIna;
        public EHPlayableCharacter CachedOpponent;
    }
    
    private static readonly int Anim_IsDead = Animator.StringToHash("IsDead");
    private static readonly int Anim_Attack = Animator.StringToHash("Attack");
    [SerializeField] private FVector2 DeadLaunchVector = FVector2.One;
    [SerializeField] private float AttackRange = 1.5f;
    [SerializeField] private FHitData AttackHitData;
    [SerializeField] private FHitData DefaultHitData;
    private EHBoxCollider2D BoxCollider;
    [SerializeField] private GameObject[] ReactivateObjects;
    [SerializeField] private GameObject[] DeactivateObjects;
    private EHMovementComponentBase MovementComponent;

    private TakoStateHolder takoStateHolder;
    private bool r_ReadyToAttack
    {
        get => takoStateHolder.ReadyToAttack;
        set => takoStateHolder.ReadyToAttack = value;
    }

    private EHNinomaeIna OwningIna
    {
        get => takoStateHolder.OwningIna;
        set => takoStateHolder.OwningIna = value;
    }

    private EHPlayableCharacter CachedOpponent
    {
        get => takoStateHolder.CachedOpponent;
        set => takoStateHolder.CachedOpponent = value;
    }

    

    protected override void Awake()
    {
        base.Awake();
        BoxCollider = GetComponent<EHBoxCollider2D>();
        if (DamageComponent)
        {
            DamageComponent.r_OnDeadEvent += OnTakoDead;
        }
        MovementComponent = GetComponent<EHMovementComponentBase>();
        takoStateHolder = actorStateHolder as TakoStateHolder;
    }

    protected override SceneComponentState InitializeActorStateHolder()
    {
        return new TakoStateHolder();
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
        if (CheckOutsideWorldBounds())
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
        BoxCollider.SetColliderActive(false);
        FVector2 AdjustedLaunchSpeed = DeadLaunchVector;
        AdjustedLaunchSpeed.X *= Mathf.Sign(r_Position.X - Instigator.GetActorPosition().X);
        ActorPhysics.r_Velocity = AdjustedLaunchSpeed;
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
        r_ReadyToAttack = false;
    }

    public override void OnDespawned()
    {
        base.OnDespawned();
        OwningIna.RemoveTako(this);
        CachedOpponent = null;
        OwningIna = null;
        if (BoxCollider) BoxCollider.SetColliderActive(true);
        ActorStateMachine.ResetTrigger(Anim_IsDead);
        ActorStateMachine.ResetTrigger(Anim_Attack);
    }

    public void SetReadyToAttack()
    {
        r_ReadyToAttack = true;
        ActorStateMachine.SetTrigger(Anim_Attack);
    }

    public void OnDespawnTako()
    {
        ActorStateMachine.ResetToDefault();
        EHGameInstance.Instance.SpawnPoolManager.DespawnObject(this);
    }

    public void OnStartTakoAttack()
    {
        ActorPhysics.r_Velocity = FVector2.Zero;
        CachedAttackComponent.SetDefaultHitData(AttackHitData);
    }

    #region rollback state
    protected override System.Type BinaryStateType => typeof(TakoStateHolder);

    protected override void WriteStateFields(EHStateWriter Writer)
    {
        base.WriteStateFields(Writer);
        Writer.Write(takoStateHolder.ReadyToAttack, "ReadyToAttack");
        Writer.WriteRef(takoStateHolder.OwningIna, "OwningIna");
        Writer.WriteRef(takoStateHolder.CachedOpponent, "CachedOpponent");
    }

    protected override void ReadStateFields(EHStateReader Reader)
    {
        base.ReadStateFields(Reader);
        takoStateHolder.ReadyToAttack = Reader.ReadBool();
        takoStateHolder.OwningIna = Reader.ReadRef<EHNinomaeIna>();
        takoStateHolder.CachedOpponent = Reader.ReadRef<EHPlayableCharacter>();
    }
    #endregion rollback state

    // Legacy holder path. Not used while UsesBinaryState is true; removed when the migration is finished
public override void LoadStateHolder(EHStateHolder ReloadedState)
    {
        base.LoadStateHolder(ReloadedState);
        takoStateHolder = ReloadedState as TakoStateHolder;
    }
}
}

