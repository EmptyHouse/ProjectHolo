using System;
using System.Collections;
using System.Collections.Generic;
using EmptyHouseGames.ProjectHolo;
using UnityEngine;

[CreateAssetMenu(fileName = "SpecialEffect", menuName = "GameplayEffects/SpecialEffect", order = 1)]
public class EHSpecialEffect : EHEffect
{
    [SerializeField]
    private Material OutlineMat;

    [SerializeField] private SpriteRenderer SpriteRef;

    [SerializeField] private int DelayBetweenSprites = 10;

    [SerializeField] 
    private List<Sprite> FollowSprites;
    
    [SerializeField]
    private bool ShowOutline;

    [SerializeField] 
    private bool ShowFadedAfterEffect;

    [SerializeField] 
    private Color OutlineColor;
    private List<SpriteRenderer> AfterEffectSprites;
    private FVector2[] PositionList;

    private SpriteRenderer AssociatedSpriteRenderer;

    public override void OnBeginEffect()
    {
        base.OnBeginEffect();
        AssociatedSpriteRenderer = EffectManagerComponent.GetAssociatedActor().SpriteComponent;
        AfterEffectSprites = new List<SpriteRenderer>();
        if (ShowFadedAfterEffect)
        {
            for (int i = 0; i < 2; ++i)
            {
                AfterEffectSprites.Add(Instantiate<SpriteRenderer>(SpriteRef));
                AfterEffectSprites[i].color = new Color(1, 1, 1, 1f - (1 + i) * .25f);
                AfterEffectSprites[i].flipX = AssociatedSpriteRenderer.flipX;
            }

            PositionList = new FVector2[(AfterEffectSprites.Count + 1) * DelayBetweenSprites];
            Array.Fill(PositionList, EffectManagerComponent.GetActorPosition());
        }
        if (ShowOutline)
        {
            List<Material> MaterialsList = new List<Material>();
            AssociatedSpriteRenderer.GetMaterials(MaterialsList);
            MaterialsList.Add(OutlineMat);
            AssociatedSpriteRenderer.SetMaterials(MaterialsList);
        }
    }

    public override void TickEffect()
    {
        base.TickEffect();
        int CurrentFrame = EHGameInstance.Instance.GameState.CurrentFrame;
        PositionList[CurrentFrame % PositionList.Length] = EffectManagerComponent.GetActorPosition();
        for (int i = 0; i < AfterEffectSprites.Count; ++i)
        {
            AfterEffectSprites[i].sprite = AssociatedSpriteRenderer.sprite;
            int Offset = EHMath.Mod(CurrentFrame - DelayBetweenSprites * (i + 1), PositionList.Length);
            AfterEffectSprites[i].transform.position = PositionList[Offset];
            AfterEffectSprites[i].transform.localScale = EffectManagerComponent.GetActorLocalScale();
        }
    }

    public override void OnEndEffect()
    {
        base.OnEndEffect();
        
    }
}
