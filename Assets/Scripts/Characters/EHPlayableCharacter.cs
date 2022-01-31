using System.Collections.Generic;
using UnityEngine;

public class EHPlayableCharacter : EHBaseActor
{
    public EHBaseController CharacterController { get; private set; }
    public EHPhysics2D CharacterPhysics { get; private set; }
    public EHAttackComponent AttackComponent { get; private set; }
    [Tooltip("The character id associated with our character. Can be used to gather information from various tables")]
    [SerializeField]
    private string CharacterId;
    public EHPlayableCharacter CachedOpponent { get; private set; }
    public EHMovementComponent CachedMovementComponent { get; private set; }

    #region override methods
    protected override void Awake()
    {
        base.Awake();
        CharacterPhysics = GetComponent<EHPhysics2D>();
        AttackComponent = GetComponent<EHAttackComponent>();
        EHCharacterData characterDataEntry = EHGameInstance.Instance.DataTableManager.GetCharacterDataById(CharacterId);
        CachedMovementComponent = GetComponent<EHMovementComponent>();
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
    }

    public override void Tick()
    {
        base.Tick();
        CheckOpponentDirection();

    }
    #endregion override methods

    public void PossessCharacter(EHBaseController CharacterController)
    {
        this.CharacterController = CharacterController;
        CharacterController.PossessedCharacter = this;
    }
    
    public string GetCharacterId()
    {
        return CharacterId;
    }

    private void CheckOpponentDirection()
    {
        float Offset = CachedOpponent.Position.X - Position.X;
        if (CachedMovementComponent.IsFacingLeft)
        {
            if (Offset < 0)
            {
                CachedMovementComponent.SetIsFacingLeft(false);
            }
        }
        else
        {
            if (Offset > 0)
            {
                CachedMovementComponent.SetIsFacingLeft(true);
            }
        }
    }
}
