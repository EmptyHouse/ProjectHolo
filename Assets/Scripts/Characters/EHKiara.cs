
using UnityEngine;

public class EHKiara : EHPlayableCharacter
{
    private readonly int Anim_CharacterWinFrame = Animator.StringToHash("WinFrame");
    [SerializeField] private EHParryEffect ParryEffectPrefab;
    [SerializeField] private EHSuperAttackEffect KiaraSuperEffect;
    [SerializeField] private EHKiaraSuperFireBreath KiaraFireBreath;
    [SerializeField] private Vector2 VerticalChargeLaunchVelocity;

    public EHParryEffect GetParryEffect() => ParryEffectPrefab;

    public void OnBeginVerticalChargeAttack()
    {
        OnBeginEXMove(1);
        ActorPhysics.Velocity = VerticalChargeLaunchVelocity;
    }

    public void OnBeginHorizontalChargeAttack()
    {
        OnBeginEXMove(1);
    }

    public void OnKiaraSuperAttack()
    {
        EHPlayerState PlayerState = CharacterController.PlayerState;
        if (PlayerState)
        {
            if (!PlayerState.AttemptUseMeter(2))
            {
                Debug.LogWarning("Not Enough Meter to Consume. How did you get here?");
                return;
            }
        }

        EHSuperAttackEffect AttackEffect = Instantiate(KiaraSuperEffect);
        EffectManagerComponent.ApplyEffect(AttackEffect);
    }

    public void OnKiaraBeginSuperFireBreadth()
    {
        EHKiaraSuperFireBreath AttackEffect = Instantiate(KiaraFireBreath);
        EffectManagerComponent.ApplyEffect(AttackEffect);
    }

    public override void OnCharacterWin()
    {
        base.OnCharacterWin();
        EHGameState State = GetGameState<EHGameState>();
        if (State)
        {
            ActorStateMachine.SetInteger(Anim_CharacterWinFrame, State.CurrentFrame % 2);
        }
    }
}
