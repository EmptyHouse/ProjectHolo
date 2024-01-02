using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class EHTrainingHitbox : MonoBehaviour
{
    [SerializeField]
    private Color HitboxColor;
    [SerializeField]
    private Color HurtboxColor;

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
        Vector3 HitboxScale = AssociatedHitbox.transform.localScale;
        HitboxSprite.size = new Vector2(HitboxScale.x, HitboxScale.y);
    }

    public void InitializeTrainingHitbox(EHHitbox Hitbox)
    {
        AssociatedHitbox = Hitbox;
        Hitbox.OnHitboxEnabled += OnHitboxEnabled;
        HitboxSprite.color = Hitbox.HitboxType == EHHitbox.EHitboxType.Hitbox ? HitboxColor : HurtboxColor;
        HitboxSprite.sortingOrder = Hitbox.HitboxType == EHHitbox.EHitboxType.Hitbox ? 10 : 9;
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
}
