using System;
using System.Collections.Generic;
using EmptyHouseGames.ProjectHolo;
using UnityEngine;

[CreateAssetMenu(fileName = "SpecialEffect", menuName = "GameplayEffects/SpecialEffect", order = 1)]
public class EHSpecialEffect : EHEffect
{
    private struct FAfterEffectTrailingData
    {
        public FVector2 LocalScale;
        public FVector2 Position;
        public Sprite Sprite;
    }

    private class SpecialEffectStateHolder : EffectStateHolder
    {
        public SpriteRenderer AssociatedSpriteRenderer;
        public EHStateMachine CachedStateMachine;
        public int CachedStateId;
        public FAfterEffectTrailingData[] AfterEffectTrailingData;
        public bool IsActive;
    }
    
    [SerializeField] private Material OutlineMat;
    [SerializeField] private Material SolidColorMat;
    [SerializeField] private SpriteRenderer SpriteRef;
    [SerializeField] private int DelayBetweenSprites = 10;
    [SerializeField] private bool ShowOutline;
    [SerializeField] private bool ShowFadedAfterEffect;
    [SerializeField] private Color OutlineColor;

    private SpecialEffectStateHolder specialEffectStateHolder;

    private SpriteRenderer AssociatedSpriteRenderer
    {
        get => specialEffectStateHolder.AssociatedSpriteRenderer;
        set => specialEffectStateHolder.AssociatedSpriteRenderer = value;
    }

    private EHStateMachine CachedAnimator
    {
        get => specialEffectStateHolder.CachedStateMachine;
        set => specialEffectStateHolder.CachedStateMachine = value;
    }

    private int CachedStateId
    {
        get => specialEffectStateHolder.CachedStateId;
        set => specialEffectStateHolder.CachedStateId = value;
    }

    private bool r_IsActive
    {
        get => specialEffectStateHolder.IsActive;
        set => specialEffectStateHolder.IsActive = value;
    }
    private FAfterEffectTrailingData[] r_AfterEffectTrailingData;


    private SpriteRenderer OutlineSprite;
    private List<SpriteRenderer> AfterEffectSprites;
    

    private void Awake()
    {
        AfterEffectSprites = new List<SpriteRenderer>();
        if (ShowFadedAfterEffect)
        {
            for (int i = 0; i < 2; ++i)
            {
                AfterEffectSprites.Add(Instantiate<SpriteRenderer>(SpriteRef));
                AfterEffectSprites[i].material = SolidColorMat;
                AfterEffectSprites[i].material.SetColor("_Color", new Color(0, 1, 1, 1f - (1 + i) * .25f));
                AfterEffectSprites[i].flipX = AssociatedSpriteRenderer.flipX;
                AfterEffectSprites[i].sortingOrder = 1;
            }
            r_AfterEffectTrailingData = new FAfterEffectTrailingData[(AfterEffectSprites.Count + 1) * DelayBetweenSprites];
            
        }
        if (ShowOutline)
        {
            OutlineSprite = Instantiate(SpriteRef, AssociatedSpriteRenderer.transform);
            OutlineSprite.sortingOrder = 1;
            OutlineSprite.flipX = AssociatedSpriteRenderer.flipX;
            OutlineSprite.transform.localPosition = FVector2.Zero;
            OutlineSprite.transform.localScale = FVector2.One;
            OutlineSprite.material = OutlineMat;
        }
        specialEffectStateHolder = EffectSaveState as SpecialEffectStateHolder;
    }

    public override void InitializeEffect(EHEffectManagerComponent EffectManagerComponent)
    {
        base.InitializeEffect(EffectManagerComponent);
        AssociatedSpriteRenderer = EffectManagerComponent.GetAssociatedActor().SpriteComponent;
        CachedAnimator = EffectManagerComponent.GetAssociatedActor().ActorStateMachine;
        FAfterEffectTrailingData OriginalData = new FAfterEffectTrailingData()
        {
            LocalScale = EffectManagerComponent.GetActorLocalScale(),
            Position = EffectManagerComponent.GetActorPosition(),
            Sprite = AssociatedSpriteRenderer.sprite,
        };
        Array.Fill(r_AfterEffectTrailingData, OriginalData);
    }

    public override void TickEffect()
    {
        if (CachedStateId != CachedAnimator.GetCurrentAnimationId())
        {
            r_ReadyToRemove = true;
        }
        base.TickEffect();
        int CurrentFrame = EHGameInstance.Instance.GameState.r_CurrentFrame;
        
        FAfterEffectTrailingData TrailingData = new FAfterEffectTrailingData()
        {
            LocalScale = r_EffectManagerComponent.GetActorLocalScale(),
            Position = r_EffectManagerComponent.GetActorPosition(),
            Sprite = AssociatedSpriteRenderer.sprite,
        };
        r_AfterEffectTrailingData[CurrentFrame % r_AfterEffectTrailingData.Length] = TrailingData;
        
        for (int i = 0; i < AfterEffectSprites.Count; ++i)
        {
            int Offset = EHMath.Mod(CurrentFrame - DelayBetweenSprites * (i + 1), r_AfterEffectTrailingData.Length);

            AfterEffectSprites[i].sprite = r_AfterEffectTrailingData[Offset].Sprite;
            AfterEffectSprites[i].transform.position = r_AfterEffectTrailingData[Offset].Position;
            AfterEffectSprites[i].transform.localScale = r_AfterEffectTrailingData[Offset].LocalScale;
        }

        OutlineSprite.sprite = AssociatedSpriteRenderer.sprite;
    }

    public override void OnBeginEffect()
    {
        base.OnBeginEffect();
        CachedStateId = CachedAnimator.GetCurrentAnimationId();
        foreach (SpriteRenderer Sprite in AfterEffectSprites)
        {
            Sprite.gameObject.SetActive(true);
        }

        OutlineSprite.gameObject.SetActive(true);

    }

    public override void OnEndEffect()
    {
        base.OnEndEffect();
        if (ShowFadedAfterEffect)
        {
            for (int i = 0; i < AfterEffectSprites.Count; ++i)
            {
                AfterEffectSprites[i].gameObject.SetActive(false);
            }
        }

        if (ShowOutline)
        {
            OutlineSprite.gameObject.SetActive(false);
        }
    }

    private void OnDestroy()
    {
        foreach (SpriteRenderer Sprite in AfterEffectSprites)
        {
            if (Sprite) Destroy(Sprite.gameObject);
        }

        if (OutlineSprite) Destroy(OutlineSprite.gameObject);
    }

    protected override EffectStateHolder CreateNewEffectSaveState()
    {
        FAfterEffectTrailingData[] TrailingData = new FAfterEffectTrailingData[r_AfterEffectTrailingData.Length];
        Array.Copy(r_AfterEffectTrailingData, TrailingData, r_AfterEffectTrailingData.Length);
        specialEffectStateHolder.AfterEffectTrailingData = TrailingData;
        return base.CreateNewEffectSaveState();
    }

    public override void LoadStateHolder(EHStateHolder ReloadState)
    {
        base.LoadStateHolder(ReloadState);
        specialEffectStateHolder = ReloadState as SpecialEffectStateHolder;
        r_AfterEffectTrailingData = specialEffectStateHolder.AfterEffectTrailingData;

        foreach (SpriteRenderer Sprite in AfterEffectSprites)
        {
            Sprite.gameObject.SetActive(r_IsActive);
        }

        OutlineSprite.gameObject.SetActive(r_IsActive);
    }
}
