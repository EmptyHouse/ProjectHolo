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
    protected override void Awake()
    {
        base.Awake();
        CharacterPhysics = GetComponent<EHPhysics2D>();
        AttackComponent = GetComponent<EHAttackComponent>();
        EHCharacterData characterDataEntry = EHGameInstance.Instance.DataTableManager.GetCharacterDataById(CharacterId);
        if (characterDataEntry != null)
        {
            AttackComponent.SetCharacterAttackTable(characterDataEntry.CharacterAttackTable);
        }
    }
    
    public void PossessCharacter(EHBaseController CharacterController)
    {
        this.CharacterController = CharacterController;
        CharacterController.PossessedCharacter = this;
    }
    
    public string GetCharacterId()
    {
        return CharacterId;
    }
}
