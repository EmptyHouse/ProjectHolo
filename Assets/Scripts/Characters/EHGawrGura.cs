using EmptyHouseGames.ProjectHolo;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Serialization;


public class EHGawrGura : EHPlayableCharacter
{
    [FormerlySerializedAs("TestEffect")] 
    public EHSpecialEffect GuraDodgeEffect;
    public EHGuraTrident GuraTrident { get; set; }
    [SerializeField]
    private EHTridentHoldEffect GuraTridentHoldEffect;
    [SerializeField]
    private float MaxDodgeRollSpeed = 10;

    protected override void Awake()
    {
        base.Awake();
        CharacterInputComponent.OnButtonInputPressed += OnButtonInputPressed;
        SpriteComponent.shadowCastingMode = ShadowCastingMode.On;
    }

    private void OnButtonInputPressed(EHBaseController.EButtonInput ButtonInput, bool PressedEvent)
    {
        if (!PressedEvent) return;

        switch (ButtonInput)
        {
            case EHBaseController.EButtonInput.Special:
                if (GuraTrident)
                {
                    GuraTrident.RedirectTrident();
                }
        
                return;
        }
    }

    public void OnTridentAttackStart()
    {
        EHTridentHoldEffect TridentHoldEffect = Instantiate(GuraTridentHoldEffect);
        EffectManagerComponent.ApplyEffect(TridentHoldEffect);
    }
    
    public void OnBeginDodgeRoll()
    {
        MovementComponent.SetMaxCustomSpeed(MaxDodgeRollSpeed);
        ActorPhysics.Velocity = new FVector2(Mathf.Sign(GetScale().X) * MaxDodgeRollSpeed, ActorPhysics.Velocity.Y);
    }

    public void OnBeginDodgeRollEX()
    {
        EHEffect Effect = Instantiate(GuraDodgeEffect);
        CharacterController.PlayerState.AttemptUseMeter(1);
        EffectManagerComponent.ApplyEffect(Effect);
        OnBeginDodgeRoll();
    }

    public void OnEndDodgeRoll()
    {
        // EHBaseController OpponentController = CharacterController.GetOpponentController();
        // EHPlayableCharacter OpponentCharacter = OpponentController.PossessedCharacter;
        // if (OpponentCharacter.BoxCollider2D.IsIntersectingCollider(BoxCollider2D))
        // {
        //     EHGameInstance.Instance.PhysicsManager.PushOutHorizontally(OpponentCharacter.BoxCollider2D, BoxCollider2D, true);
        // }

        ActorPhysics.Velocity = FVector2.Zero;
    }
}
