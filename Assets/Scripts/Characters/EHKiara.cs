using EmptyHouseGames.ProjectHolo.GameplayEffects;
using EmptyHouseGames.ProjectHolo.Managers;
using EmptyHouseGames.ProjectHolo.PlayerState;

using UnityEngine;

namespace EmptyHouseGames.ProjectHolo.Characters
{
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
            EHParryStartEffect ParryStartEffect = EHGameInstance.Instance.SpawnPoolManager.SpawnEffect(ParryStartEffectPrefab);
            EffectManagerComponent.ApplyEffect(ParryStartEffect);
        }

        public void OnBeginVerticalChargeAttack()
        {
            EHKiaraChargeUppercut ChargeEffect = EHGameInstance.Instance.SpawnPoolManager.SpawnEffect(KiaraChargeUppercutEffect);
            EffectManagerComponent.ApplyEffect(ChargeEffect);
        }

        public void OnBeginVerticalChargeAttackEX()
        {
            OnBeginVerticalChargeAttackMed();
        }

        public void OnBeginVerticalChargeAttackMed()
        {
            EHKiaraChargeUppercut ChargeEffect = EHGameInstance.Instance.SpawnPoolManager.SpawnEffect(KiaraChargeUppercutMedEffect);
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

            EHSuperAttackEffect AttackEffect = EHGameInstance.Instance.SpawnPoolManager.SpawnEffect(KiaraSuperEffect);
            EffectManagerComponent.ApplyEffect(AttackEffect);
        }

        public void OnKiaraBeginSuperFireBreadth()
        {
            EHKiaraSuperFireBreath AttackEffect = EHGameInstance.Instance.SpawnPoolManager.SpawnEffect(KiaraFireBreath);
            EffectManagerComponent.ApplyEffect(AttackEffect);
        }

        public override void OnCharacterWin()
        {
            base.OnCharacterWin();
            EHGameState State = GetGameState<EHGameState>();
            if (State)
            {
                ActorStateMachine.SetInteger(Anim_CharacterWinFrame, State.r_CurrentFrame % 2);
            }
        }
    }
}
