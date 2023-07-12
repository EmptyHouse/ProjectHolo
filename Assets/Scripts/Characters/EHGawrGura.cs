using EmptyHouseGames.ProjectHolo;
using UnityEngine;



public class EHGawrGura : EHPlayableCharacter
{
    public EHSpecialEffect TestEffect;
    public EHGuraTrident GuraTrident { get; set; }
    [SerializeField]
    private EHTridentHoldEffect GuraTridentHoldEffect;
    [SerializeField]
    private float MaxDodgeRollSpeed = 10;

    protected override void Awake()
    {
        base.Awake();
        CharacterInputComponent.OnButtonInputPressed += OnButtonInputPressed;
    }

    protected override void Start()
    {
        base.Start();
        EffectManagerComponent.ApplyEffect(Instantiate(TestEffect));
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
        ActorPhysics.Velocity = new FVector2(MaxDodgeRollSpeed, ActorPhysics.Velocity.Y);
    }
}
