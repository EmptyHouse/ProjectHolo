using EmptyHouseGames.ProjectHolo.Characters;
using EmptyHouseGames.ProjectHolo.GameplayEffects;
using EmptyHouseGames.ProjectHolo.Managers;
using UnityEngine;

namespace EmptyHouseGames.ProjectHolo.Training
{
    public class EHTrainingHitstunMeter : MonoBehaviour
    {
        private const int CountPerUnit = 12;
        private const int MaxFrames = 36;

        [SerializeField] private Color DefaultColor = Color.green;
        [SerializeField] private Color LessThan10Color = Color.yellow;
        [SerializeField] private Color LessThan5Color = Color.red;
    
        private SpriteRenderer HitboxSpriteRenderer;
        private EHPlayableCharacter CachedCharacter;
        private EHHitstunEffect CurrentEffect;

        private void OnEffectAdded(EEffectType EffectType)
        {
            if (EffectType == EEffectType.HitStun)
            {
                CurrentEffect = (EHHitstunEffect)CachedCharacter.EffectManagerComponent.GetFirstEffectOfType(EEffectType.HitStun);
                HitboxSpriteRenderer.gameObject.SetActive(true);
            }
        }

        private void OnEffectRemoved(EEffectType EffectType)
        {
            if (EffectType == EEffectType.HitStun)
            {
                CurrentEffect = null;
                HitboxSpriteRenderer.gameObject.SetActive(false);
            }
        }

        private void Awake()
        {
            EHGameUserSettings Settings = EHGameInstance.Instance.GetGameUserSettings();
            Settings.OnTrainingOptionsChanged += OnTrainingSettingsUpdated;
            HitboxSpriteRenderer = GetComponentInChildren<SpriteRenderer>();
        }
    
        private void OnDestroy()
        {
            if (!EHGameInstance.Instance) return;
            EHGameUserSettings Settings = EHGameInstance.Instance.GetGameUserSettings();
            if (Settings != null)
            {
                Settings.OnTrainingOptionsChanged -= OnTrainingSettingsUpdated;
            }
        }

        public void InitializeHistunMeter(EHPlayableCharacter Character)
        {
            CachedCharacter = Character;
            CachedCharacter.OnCharacterResetEvent += OnCharacterResetEvent;
            CachedCharacter.EffectManagerComponent.r_OnEffectAdded += OnEffectAdded;
            CachedCharacter.EffectManagerComponent.r_OnEffectRemoved += OnEffectRemoved;
            HitboxSpriteRenderer.gameObject.SetActive(false);
            OnTrainingSettingsUpdated(); // turn it on or off based on the current setting
        }

        private void LateUpdate()
        {
            if (!CurrentEffect) return;
            int Duration = CurrentEffect.GetHitstunFramesRemaining();
            float MeterSize = (float) Duration / CountPerUnit;
            HitboxSpriteRenderer.color = GetColorForMeter(Duration);
            MeterSize = Mathf.Min(MeterSize, (float) MaxFrames / CountPerUnit);
            HitboxSpriteRenderer.size = new Vector2(MeterSize, .15f);
        }

        private void OnTrainingSettingsUpdated()
        {
            EHGameUserSettings Settings = EHGameInstance.Instance.GetGameUserSettings();
            bool ShouldShowMeter = Settings.GetShowTrainingHitstun();
            gameObject.SetActive(ShouldShowMeter);
        }

        private Color GetColorForMeter(int HitstunFrames)
        {
            if (HitstunFrames <= 5) return LessThan5Color;
            if (HitstunFrames <= 10) return LessThan10Color;
            return DefaultColor;
        }

        private void OnCharacterResetEvent()
        {
            HitboxSpriteRenderer.gameObject.SetActive(false);
        }
    }
}