using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class EHHealthBar : MonoBehaviour, ITickable, ISerializable
{
    public class HealthBarStateHolder : EHStateHolder
    {
        public int CachedHealth;
        public int CurrentDisplayedHealth;
    }

    public EHSlider TopSliderBar;
    public EHSlider BottomSlider;
    private HealthBarStateHolder healthStateHolder = new HealthBarStateHolder();
    private EHDamageableComponent CachedCharacterDamageComponent;

    private int CachedHealth { get { return healthStateHolder.CachedHealth; } set { healthStateHolder.CachedHealth = value; }  }
    private int CurrentDisplayedHealth { get { return healthStateHolder.CurrentDisplayedHealth; } set { healthStateHolder.CurrentDisplayedHealth = value; } }


    public void InitializeHealthBar(EHPlayableCharacter Character)
    {
        if (Character == null)
        {
            Debug.LogWarning("Character was null.....");
            return;
        }
        EHDamageableComponent CharacterDamageableComponent = Character.GetComponent<EHDamageableComponent>();
        if (CharacterDamageableComponent == null)
        {
            Debug.LogWarning("Character '" + Character.name + "' did not have a Damageable Component attached. Cannot track health in UI component");
            return;
        }
        CachedCharacterDamageComponent = CharacterDamageableComponent;
        CharacterDamageableComponent.OnHealthUpdatedEvent += OnCharacterHealthUpdated;
        TopSliderBar.SetMaxValue(CharacterDamageableComponent.MaxHealth);
        TopSliderBar.SetValue(CharacterDamageableComponent.Health);
    }

    public void OnCharacterHealthUpdated(FHitData HitData)
    {
        TopSliderBar.SetValue(CachedCharacterDamageComponent.Health);
    }

    #region override methods
    public void Tick()
    {

    }

    public void LoadStateHolder(EHStateHolder ReloadedState)
    {
        healthStateHolder = (HealthBarStateHolder)ReloadedState;
    }

    public EHStateHolder SaveStateHolder()
    {
        return healthStateHolder;
    }
    #endregion override methods
}
