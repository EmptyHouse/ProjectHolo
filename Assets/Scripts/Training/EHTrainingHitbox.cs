using UnityEngine;

using EmptyHouseGames.ProjectHolo.Characters;
using EmptyHouseGames.ProjectHolo.GameplayEffects;
using EmptyHouseGames.ProjectHolo.Hitbox;
using EmptyHouseGames.ProjectHolo.Managers;

namespace EmptyHouseGames.ProjectHolo.Training
{
    public class EHTrainingHitbox : MonoBehaviour
    {
        [SerializeField] private Color HitboxColor;
        [SerializeField] private Color HurtboxColor;
        [SerializeField] private Color GrabboxColor;
        [SerializeField] private Color HitstunColor;

        private SpriteRenderer HitboxSprite;
        private EHHitbox AssociatedHitbox;

        private void Awake()
        {
            HitboxSprite = GetComponent<SpriteRenderer>();
            EHGameUserSettings Settings = EHGameInstance.Instance.GetGameUserSettings();
            Settings.OnTrainingOptionsChanged += UpdateTrainingHitboxEnabled;
        }

        private void OnDestroy()
        {
            if (!EHGameInstance.Instance) return;
        
            EHGameUserSettings Settings = EHGameInstance.Instance.GetGameUserSettings();
            if (Settings != null)
            {
                Settings.OnTrainingOptionsChanged -= UpdateTrainingHitboxEnabled;
            }
        }

        private void LateUpdate()
        {
            transform.localPosition = AssociatedHitbox.transform.localPosition;
            transform.rotation = Quaternion.identity;
            Vector3 HitboxScale = AssociatedHitbox.transform.localScale;
            HitboxSprite.size = new Vector2(HitboxScale.x, HitboxScale.y);
        }

        public void InitializeTrainingHitbox(EHHitbox Hitbox)
        {
            AssociatedHitbox = Hitbox;
            Hitbox.OnHitboxEnabled += OnHitboxEnabled;
            switch (Hitbox.HitboxType)
            {
                case EHHitbox.EHitboxType.Hitbox: HitboxSprite.color = HitboxColor;
                    break;
                case EHHitbox.EHitboxType.Hurtbox: HitboxSprite.color = HurtboxColor;
                    break;
                case EHHitbox.EHitboxType.Grabbox: HitboxSprite.color = GrabboxColor;
                    break;
                default:
                    HitboxSprite.color = Color.magenta;
                    Debug.LogWarning("Invalid Hitbox Type... no color setup");
                    break;
            }
            HitboxSprite.sortingOrder = Hitbox.HitboxType == EHHitbox.EHitboxType.Hitbox ? 10 : 9;
            EHActor OwningActor = AssociatedHitbox.CachedHitboxComponent.GetActorOwner();
            if (OwningActor is EHPlayableCharacter Character)
            {
                Character.EffectManagerComponent.r_OnEffectAdded += OnHitstunApplied;
                Character.EffectManagerComponent.r_OnEffectRemoved += OnHitstunRemoved;
                Character.OnCharacterResetEvent += OnResetEvent;
            }
        }

        private void OnHitboxEnabled(bool IsEnabled)
        {
            UpdateTrainingHitboxEnabled();
        }

        private void UpdateTrainingHitboxEnabled()
        {
            EHGameUserSettings Settings = EHGameInstance.Instance.GetGameUserSettings();
            bool ShouldShowHitbox = Settings.GetShowTrainingHitboxes() && AssociatedHitbox.gameObject.activeSelf;
            gameObject.SetActive(ShouldShowHitbox);
        }

        private void OnHitstunApplied(EEffectType EffectType)
        {
            if (EffectType != EEffectType.HitStun) return;
            if (AssociatedHitbox.HitboxType != EHHitbox.EHitboxType.Hurtbox) return;
            HitboxSprite.color = HitstunColor;
        }

        private void OnHitstunRemoved(EEffectType EffectType)
        {
            if (EffectType != EEffectType.HitStun) return;
            if (AssociatedHitbox.HitboxType != EHHitbox.EHitboxType.Hurtbox) return;
            HitboxSprite.color = HurtboxColor;
        }

        private void OnResetEvent()
        {
            if (AssociatedHitbox.HitboxType == EHHitbox.EHitboxType.Hurtbox)
                HitboxSprite.color = HurtboxColor;
        }
    }
}