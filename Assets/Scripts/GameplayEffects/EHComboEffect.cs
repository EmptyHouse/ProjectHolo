using EmptyHouseGames.ProjectHolo.CharacterComponent;

namespace EmptyHouseGames.ProjectHolo.GameplayEffects
{
    public class EHComboEffect : EHStackableEffect
    {
        public override void InitializeEffect(EHEffectManagerComponent EffectManager)
        {
            base.InitializeEffect(EffectManager);
            EffectType = EEffectType.Combo;
            EffectManager.r_OnEffectRemoved += OnHitstunEffectRemoved;
        }

        public void OnHitstunEffectRemoved(EEffectType EffectType)
        {
            // If a character is no longer in hitstun, it should no longer be considered a true combo
            if (EffectType == EEffectType.HitStun)
            {
                ResetStack();
            }
        }
    }

}
