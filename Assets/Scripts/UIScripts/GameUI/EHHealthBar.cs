using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class EHHealthBar : MonoBehaviour, ITickable, ISerializable
{
    public class EHHealthBarState : EHStateHolder
    {
        public int CachedHealth;
        public int CurrentDisplayedHealth;
    }

    [Tooltip("The display for our character actual remaining health")]
    public EHSlider TopSliderBar;
    [Tooltip("The display for our character's potential remaining health")]
    public EHSlider BottomSlider;

    // Member variables
    private EHHealthBarState HealthStateHolder = new EHHealthBarState();
    private EHDamageableComponent CachedCharacterDamageComponent;

    private int CachedHealth { get { return HealthStateHolder.CachedHealth; } set { HealthStateHolder.CachedHealth = value; }  }
    private int CurrentDisplayedHealth { get { return HealthStateHolder.CurrentDisplayedHealth; } set { HealthStateHolder.CurrentDisplayedHealth = value; } }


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

    MonoBehaviour ITickable.BaseBehaviour { get { return this; } }

    public void LoadStateHolder(EHStateHolder ReloadedState)
    {
        HealthStateHolder = (EHHealthBarState)ReloadedState;
    }

    public EHStateHolder SaveStateHolder()
    {
        return HealthStateHolder;
    }
    #endregion override methods
}
