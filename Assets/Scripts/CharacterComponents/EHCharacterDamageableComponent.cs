using UnityEngine;
using EmptyHouseGames.ProjectHolo;
using Steamworks.Data;

public class EHCharacterDamageableComponent : EHDamageableComponent, ITickable
{
    public enum EHitStunType
    {
        None,
        HitStun,
        ShieldStun,
    }

    private readonly int AnimHitType = Animator.StringToHash("HitType");
    private readonly int AnimHitStun = Animator.StringToHash("HitStun");
    private readonly int AnimWasHit = Animator.StringToHash("WasHit");

    public class EHCharacterDamageableState : EHDamageableState
    {
        public int RegenHealth;//The health that can be regenerated over time. 
        public int HitstunEndFrame = -1;
        public int ShieldStunFrames = -1;
        public EHitStunType HitStunType = EHitStunType.None;
    }

    // Mark this value true if we can block
    [HideInInspector]
    public bool AnimCanBlock = false;
    
    protected EHCharacterDamageableState CharacterDamageState;
    protected EHPlayableCharacter CachedCharacter;
    protected int r_HitStunEndFrame 
    { 
        get => CharacterDamageState.HitstunEndFrame;
        set => CharacterDamageState.HitstunEndFrame = value;
    }
    
    protected EHitStunType r_HitStunType
    {
        get => CharacterDamageState.HitStunType;
        set => CharacterDamageState.HitStunType = value;
    }

    // Make sure these are added to save state if this workstata
    private bool HitFromLeft = false;
    // this will also need to be added to our save state
    private FVector2 KnockBack;
    // 
    private EHCharacterInputComponent InputComponent;

    protected override void Awake()
    {
        base.Awake();
        InputComponent = GetComponent<EHCharacterInputComponent>();
        CharacterDamageState = (EHCharacterDamageableState)damageState;
        CachedCharacter = (EHPlayableCharacter) AssociatedActor;
        if (CachedCharacter != null)
        {
            EHCharacterStats Stats =
                EHGameInstance.Instance.DataTableManager.GetCharacterDataById(CachedCharacter.GetCharacterId()).CharacterStats;
            MaxHealth = Stats.MaxHealth;
            Health = MaxHealth;
        }
    }

    public void Tick()
    {
        if (EHGameInstance.Instance.GameState.CurrentFrame == r_HitStunEndFrame)
        {
            OnHitStunEnd();
        }
        if (r_HitStunEndFrame > EHGameInstance.Instance.GameState.CurrentFrame)
        {
            //CachedPhysics.Velocity = new FVector2((HitFromLeft ? 1 : -1) * KnockBack.X, KnockBack.Y);
        }
    }

    public MonoBehaviour BaseBehaviour => this;

    #region override functions
    public override bool TakeDamage(EHAttackComponent AttackSource, FHitData HitData)
    {
        base.TakeDamage(AttackSource, HitData);
        
        // AssociatedActor.ApplyHitFreeze(HitData.HitFreezeFrames);
        EHHitFreezeEffect HitFreeze = ScriptableObject.CreateInstance<EHHitFreezeEffect>();
        HitFreeze.FramesRemainingForHitFreeze = HitData.HitFreezeFrames;
        CachedCharacter.EffectManagerComponent.ApplyEffect(HitFreeze);

        // Apply hitstun
        HitFromLeft = AttackSource.GetActorPosition().X - GetActorPosition().X < 0;
        bool WasBlocking = false;
        if (AnimCanBlock)
        {
            WasBlocking = ((HitFromLeft ? -1 : 1) * InputComponent.GetInputDirection().X) < 0;
        }
        // NOTE: We may want draw order to be in the PlayableCharacter instead
        CharacterAnimator.SetDrawOrder(EDrawLayer.BottomCharacter);
        r_HitStunType = WasBlocking ? EHitStunType.ShieldStun : EHitStunType.HitStun;
        int HitStunFrames = WasBlocking ? HitData.ShieldStunFrames : HitData.HitStunFrames;
        if (HitStunFrames <= 0) return false;

        // Apply the appropriate animation events
        CharacterAnimator.SetInteger(AnimHitType, (int)r_HitStunType);
        CharacterAnimator.SetTrigger(AnimWasHit);
        CharacterAnimator.SetInteger(AnimHitType, (int)HitData.AttackType);
        CharacterAnimator.UpdateAnimatorZeroTime();

        r_HitStunEndFrame = EHGameInstance.Instance.GameState.CurrentFrame + HitStunFrames;
        CachedPhysics.Velocity = new FVector2(CachedPhysics.Velocity.X, HitData.Knockback.y);
        KnockBack = new FVector2(HitData.Knockback.x, 0);
        return true;
    }

    public override void LoadStateHolder(EHStateHolder ReloadedState)
    {
        base.LoadStateHolder(ReloadedState);
    }

    private void OnHitStunEnd()
    {
        r_HitStunType = EHitStunType.None;
        CharacterAnimator.SetInteger(AnimHitStun, (int)r_HitStunType);
    }

    protected override EHDamageableState InitializeDamageableState()
    {
        return new EHCharacterDamageableState();
    }
    #endregion override functions
}
