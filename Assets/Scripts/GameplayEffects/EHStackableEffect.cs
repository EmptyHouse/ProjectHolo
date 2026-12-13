using EmptyHouseGames.ProjectHolo.CharacterComponent;

using UnityEngine.Events;

namespace EmptyHouseGames.ProjectHolo.GameplayEffects
{
    public class EHStackableEffect : EHEffect
    {
        public UnityAction<int> OnStackCountUpdatedDel;
        // Stored in the saved state so a rollback restores the combo count
        public int StackCount
        {
            get => EffectSaveState.StackCount;
            private set => EffectSaveState.StackCount = value;
        }

        public override void InitializeEffect(EHEffectManagerComponent EffectManager)
        {
            base.InitializeEffect(EffectManager);
            StackType = EStackType.Stackable;
        }

        public void IncrementStack(int Count = 1)
        {
            StackCount += Count;
            OnStackCountUpdated();
        }
    
        public void DecrementStack(int Count = 1)
        {
            StackCount -= Count;
            OnStackCountUpdated();
        }

        public void ResetStack()
        {
            StackCount = 0;
            OnStackCountUpdated();
        }

        public virtual void OnStackCountUpdated()
        {
            OnStackCountUpdatedDel?.Invoke(StackCount);
        }
    }

}
