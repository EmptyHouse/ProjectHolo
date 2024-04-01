using EmptyHouseGames.ProjectHolo;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Serialization;


public class EHGawrGura : EHPlayableCharacter
{
    public EHGuraTrident GuraTrident { get; set; }
    [SerializeField]
    private EHTridentHoldEffect GuraTridentHoldEffect;
    [SerializeField]
    private float MaxDodgeRollSpeed = 10;
    [SerializeField] 
    private EHSuperAttackEffect GreatSakamataStrikeEffect;
    public int TridentChargeStartFrame { get; private set; }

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

    public void OnBeginTridentCharge()
    {
        TridentChargeStartFrame = GetGameState<EHGameState>().CurrentFrame;
    }

    public void OnTridentAttackStart()
    {
        EffectManagerComponent.RemoveEffectByType(EEffectType.Dash);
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
        OnBeginEXMove(1);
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

    public void OnGreatSakamataStrike()
    {
        EHPlayerState PlayerState = CharacterController.PlayerState;
        if (PlayerState)
        {
            if (!PlayerState.AttemptUseMeter(2))
            {
                Debug.LogWarning("Not Enough Meter to consume. How did I get here?");
                return;
            }
        }

        EHSuperAttackEffect AttackEffect = Instantiate(GreatSakamataStrikeEffect);
        EffectManagerComponent.ApplyEffect(AttackEffect);
    }
}
