using System;
using System.Collections;
using System.Collections.Generic;
using EmptyHouseGames.ProjectHolo;
using UnityEngine;

[CreateAssetMenu(fileName = "SpecialEffect", menuName = "GameplayEffects/SpecialEffect", order = 1)]
public class EHSpecialEffect : EHEffect
{
    [SerializeField, Tooltip("If this animations is not null and the animation clip is not currently playing it will end the effect")]
    private AnimationClip ListenAnimation;
    [SerializeField]
    private Material OutlineMat;

    [SerializeField] 
    private Material SolidColorMat;

    [SerializeField] private SpriteRenderer SpriteRef;

    [SerializeField] private int DelayBetweenSprites = 10;

    private SpriteRenderer OutlineSprite;
    
    [SerializeField]
    private bool ShowOutline;

    [SerializeField] 
    private bool ShowFadedAfterEffect;

    [SerializeField] 
    private Color OutlineColor;
    private List<SpriteRenderer> AfterEffectSprites;
    private FVector2[] PositionList;

    private SpriteRenderer AssociatedSpriteRenderer;
    private EHAnimator CachedAnimator;
    private int AnimationClipHash = 0;
    
    private void Awake()
    {
        if (ListenAnimation)
        {
            AnimationClipHash = Animator.StringToHash(ListenAnimation.name);
        }
    }

    public override void OnBeginEffect()
    {
        base.OnBeginEffect();
        AssociatedSpriteRenderer = EffectManagerComponent.GetAssociatedActor().SpriteComponent;
        CachedAnimator = EffectManagerComponent.GetAssociatedActor().CharacterAnimator;
        AfterEffectSprites = new List<SpriteRenderer>();
        if (ShowFadedAfterEffect)
        {
            for (int i = 0; i < 2; ++i)
            {
                AfterEffectSprites.Add(Instantiate<SpriteRenderer>(SpriteRef));
                AfterEffectSprites[i].material = SolidColorMat;
                AfterEffectSprites[i].material.SetColor("_Color", new Color(0, 1, 1, 1f - (1 + i) * .25f));
                AfterEffectSprites[i].flipX = AssociatedSpriteRenderer.flipX;
            }

            PositionList = new FVector2[(AfterEffectSprites.Count + 1) * DelayBetweenSprites];
            Array.Fill(PositionList, EffectManagerComponent.GetActorPosition());
        }
        if (ShowOutline)
        {
            OutlineSprite = Instantiate(SpriteRef);
            OutlineSprite.flipX = AssociatedSpriteRenderer.flipX;
            OutlineSprite.transform.SetParent(AssociatedSpriteRenderer.transform);
            OutlineSprite.transform.localPosition = FVector2.Zero;
            OutlineSprite.transform.localScale = FVector2.One;
            OutlineSprite.material = OutlineMat;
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

        OutlineSprite.sprite = AssociatedSpriteRenderer.sprite;
        if (AnimationClipHash != 0 &&AnimationClipHash != CachedAnimator.GetCurrentAnimationId())
        {
            readyToRemove = true;
        }
    }

    public override void OnEndEffect()
    {
        base.OnEndEffect();
        if (ShowFadedAfterEffect)
        {
            for (int i = 0; i < AfterEffectSprites.Count; ++i)
            {
                Destroy(AfterEffectSprites[i].gameObject);
                AfterEffectSprites[i] = null;
            }
            AfterEffectSprites.Clear();
        }

        if (ShowOutline)
        {
            Destroy(OutlineSprite.gameObject);
        }
    }
}
