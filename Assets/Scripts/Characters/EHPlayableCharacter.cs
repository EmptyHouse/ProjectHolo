using UnityEngine;
using EmptyHouseGames.ProjectHolo.CharacterComponent;

public class EHPlayableCharacter : EHActor, ITickable
{
    public const int MaxStamina = 1000;
    public const int MaxStaminaBars = 5;
    private class PlayableCharacterState : ActorState
    {
        public int TotalStamina = 0;
    }
    
    [Tooltip("The character id associated with our character. Can be used to gather information from various tables")]
    [SerializeField]
    private string CharacterId;
    public EHBaseController CharacterController { get; private set; }
    public EHPhysics2D CharacterPhysics { get; private set; }
    public EHCharacterAttackComponent AttackComponent { get; private set; }
    public EHCharacterDamageableComponent DamageComponent { get; private set; }
    public EHPlayableCharacter CachedOpponent { get; private set; }
    public EHMovementComponent MovementComponent { get; private set; }
    public EHEffectManagerComponent EffectManagerComponent { get; private set; }
    public EHCharacterPalette CharacterPalette { get; private set; }

    #region override methods
    protected override void Awake()
    {
        base.Awake();
        CharacterPhysics = GetComponent<EHPhysics2D>();
        AttackComponent = GetComponent<EHCharacterAttackComponent>();
        DamageComponent = GetComponent<EHCharacterDamageableComponent>();
        EHCharacterData characterDataEntry = EHGameInstance.Instance.DataTableManager.GetCharacterDataById(CharacterId);
        MovementComponent = GetComponent<EHMovementComponent>();
        EffectManagerComponent = GetComponent<EHEffectManagerComponent>();
        CharacterPalette = GetComponent<EHCharacterPalette>();
        
        if (characterDataEntry != null)
        {
            AttackComponent.SetCharacterAttackTable(characterDataEntry.CharacterAttackTable);
        }
    }

    protected virtual void Start()
    {
        EHBaseController OpponentController = EHGameInstance.Instance.GameState.GetOpponentController(CharacterController);
        if (OpponentController == null)
        {
            Debug.LogError("Opponent Controller was not valid");
            return;
        }
        CachedOpponent = OpponentController.PossessedCharacter;
        
        // Setup the character's shadow
        EHCharacterShadow CharacterShadow = GetComponentInChildren<EHCharacterShadow>();
        if (CharacterShadow)
        {
            CharacterShadow.AssociatedCharacter = this;
            CharacterShadow.transform.SetParent(null);
        }
        else
        {
            Debug.LogWarning("No Character Shadow was set up for " + name);
        }
    }

    public virtual void Tick()
    {
        CheckOpponentDirection();
    }

    protected override SceneComponentState InitializeActorStateHolder()
    {
        return new PlayableCharacterState();
    }

    #endregion override methods
    /**
     * Allows the appropriate controller to possess our character
     */
    public void PossessCharacter(EHBaseController CharacterController)
    {
        this.CharacterController = CharacterController;
        CharacterController.PossessedCharacter = this;
    }
    
    /**
     * Return our character Id
     */
    public string GetCharacterId()
    {
        return CharacterId;
    }

    /**
     * Checks whether or not our character should change directions based on the orientation of our opponent.
     * NOTE: since this only relates to the two characters on the screen, this seemed like the appropriate place to put this
     */
    private void CheckOpponentDirection()
    {
        // Might need an event to tell the animator to turn around if in a valid state
        float Offset = CachedOpponent.r_Position.X - r_Position.X;
        if (MovementComponent.r_IsFacingLeft)
        {
            if (Offset > 0)
            {
                MovementComponent.SetIsFacingLeft(false, false);
            }
        }
        else
        {
            if (Offset < 0)
            {
                MovementComponent.SetIsFacingLeft(true, false);
            }
        }
    }

    public void ResetPlayerCharacter()
    {
        CharacterAnimator.ResetToIdle();
        CharacterPhysics.Velocity = Vector2.zero;
        DamageComponent.ResetDamageComponent();
    }
}
