
using UnityEngine;

public class EHKiara : EHPlayableCharacter
{
    private readonly int Anim_CharacterWinFrame = Animator.StringToHash("WinFrame");
    [SerializeField] private EHParryStartEffect ParryStartEffectPrefab;
    [SerializeField] private EHParryEffect ParryEffectPrefab;
    [SerializeField] private EHSuperAttackEffect KiaraSuperEffect;
    [SerializeField] private EHKiaraSuperFireBreath KiaraFireBreath;
    [SerializeField] private EHKiaraChargeUppercut KiaraChargeUppercutEffect;
    [SerializeField] private EHKiaraChargeUppercut KiaraChargeUppercutMedEffect;

    public EHParryEffect GetParryEffect() => ParryEffectPrefab;

    public void OnBeginParryStart()
    {
        EHParryStartEffect ParryStartEffect = Instantiate(ParryStartEffectPrefab);
        EffectManagerComponent.ApplyEffect(ParryStartEffect);
    }

    public void OnBeginVerticalChargeAttack()
    {
        EHKiaraChargeUppercut ChargeEffect = Instantiate(KiaraChargeUppercutEffect);
        EffectManagerComponent.ApplyEffect(ChargeEffect);
    }

    public void OnBeginVerticalChargeAttackEX()
    {
        OnBeginVerticalChargeAttackMed();
    }

    public void OnBeginVerticalChargeAttackMed()
    {
        EHKiaraChargeUppercut ChargeEffect = Instantiate(KiaraChargeUppercutMedEffect);
        EffectManagerComponent.ApplyEffect(ChargeEffect);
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
