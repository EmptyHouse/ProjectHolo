using EmptyHouseGames.ProjectHolo.Managers;
using EmptyHouseGames.ProjectHolo.Physics;

using UnityEngine;

namespace EmptyHouseGames.ProjectHolo.Training
{
    public class EHTrainingCollider2D : MonoBehaviour
    {
        private SpriteRenderer ColliderHitboxRenderer;
        private EHBoxCollider2D AssociateCollider;

        private void Awake()
        {
            ColliderHitboxRenderer = GetComponent<SpriteRenderer>();
            EHGameUserSettings Settings = EHGameInstance.Instance.GetGameUserSettings();
            Settings.OnTrainingOptionsChanged += OnTrainingHitboxEnabled;
            ColliderHitboxRenderer.sortingOrder = 11;
        }

        private void OnDestroy()
        {
            if (!EHGameInstance.Instance) return;
            EHGameUserSettings Settings = EHGameInstance.Instance.GetGameUserSettings();
            if (Settings != null)
            {
                Settings.OnTrainingOptionsChanged -= OnTrainingHitboxEnabled;
            }
        }

        private void LateUpdate()
        {
            transform.position = AssociateCollider.r_BoxRect.GetCenterPoint();
            ColliderHitboxRenderer.size = AssociateCollider.r_BoxRect.RectSize;
        }

        public void InitializeTrainingCollider(EHBoxCollider2D Collider)
        {
            this.AssociateCollider = Collider;
        }
    

        private void OnTrainingHitboxEnabled()
        {
            EHGameUserSettings Settings = EHGameInstance.Instance.GetGameUserSettings();
            bool ShouldShowCollider = Settings.GetShowTrainingHitboxes();
            gameObject.SetActive(ShouldShowCollider);
        }
    }
}
