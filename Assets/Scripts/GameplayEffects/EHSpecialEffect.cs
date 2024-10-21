using System;
using System.Collections.Generic;
using EmptyHouseGames.ProjectHolo;
using UnityEngine;
using Vector2 = System.Numerics.Vector2;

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


    protected override void Awake()
    {
        base.Awake();
        if (Application.isPlaying) InitializeSpritesForSpecial();
        specialEffectStateHolder = EffectSaveState as SpecialEffectStateHolder;
    }

    private void InitializeSpritesForSpecial()
    {
        AfterEffectSprites = new List<SpriteRenderer>();
        if (ShowFadedAfterEffect)
        {
            for (int i = 0; i < 2; ++i)
            {
                AfterEffectSprites.Add(Instantiate<SpriteRenderer>(SpriteRef));
                AfterEffectSprites[i].sortingOrder = 1;
                AfterEffectSprites[i].material = SolidColorMat;
                AfterEffectSprites[i].material.SetColor("_Color", new Color(0, 1, 1, 1f - (1 + i) * .25f));

            }
            r_AfterEffectTrailingData = new FAfterEffectTrailingData[(AfterEffectSprites.Count + 1) * DelayBetweenSprites];
        }
        OutlineSprite = Instantiate(SpriteRef);
        OutlineSprite.material = OutlineMat; 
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
        
        foreach (var Sprite in AfterEffectSprites)
        {
            Sprite.flipX = AssociatedSpriteRenderer.flipX;
        }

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
        for (int i = 0; i < AfterEffectSprites.Count; ++i)
        {
            int Offset = EHMath.Mod(CurrentFrame - DelayBetweenSprites * (i + 1), r_AfterEffectTrailingData.Length);

            AfterEffectSprites[i].sprite = r_AfterEffectTrailingData[Offset].Sprite;
            AfterEffectSprites[i].transform.position = r_AfterEffectTrailingData[Offset].Position;
            AfterEffectSprites[i].transform.localScale = r_AfterEffectTrailingData[Offset].LocalScale;
        }
        r_AfterEffectTrailingData[CurrentFrame % r_AfterEffectTrailingData.Length] = TrailingData;

        OutlineSprite.sprite = AssociatedSpriteRenderer.sprite;
    }

    public override void OnBeginEffect()
    {
        base.OnBeginEffect();
        r_IsActive = true;
        CachedStateId = CachedAnimator.GetCurrentAnimationId();
        foreach (SpriteRenderer Sprite in AfterEffectSprites)
        {
            Sprite.gameObject.SetActive(true);
            Sprite.sprite = AssociatedSpriteRenderer.sprite;
            Sprite.transform.position = AssociatedSpriteRenderer.transform.position;
        }

        OutlineSprite.gameObject.SetActive(true);
        OutlineSprite.sortingOrder = 1;
        OutlineSprite.flipX = AssociatedSpriteRenderer.flipX;
        OutlineSprite.transform.SetParent(r_EffectManagerComponent.GetAssociatedActor().transform);
        OutlineSprite.transform.localPosition = FVector2.Zero;
        OutlineSprite.transform.localScale = Vector3.one;

    }

    public override void OnEndEffect()
    {
        base.OnEndEffect();
        r_IsActive = false;
        if (ShowFadedAfterEffect)
        {
            for (int i = 0; i < AfterEffectSprites.Count; ++i)
            {
                AfterEffectSprites[i].gameObject.SetActive(false);
            }
        }

        OutlineSprite.gameObject.SetActive(false);
        OutlineSprite.transform.SetParent(null);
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
        return new SpecialEffectStateHolder();
    }

    public override EHStateHolder SaveStateHolder()
    {
        FAfterEffectTrailingData[] TrailingData = new FAfterEffectTrailingData[r_AfterEffectTrailingData.Length];
        if (r_IsActive)  Array.Copy(r_AfterEffectTrailingData, TrailingData, r_AfterEffectTrailingData.Length);
        specialEffectStateHolder.AfterEffectTrailingData = TrailingData;
        return base.SaveStateHolder();
    }

    public override void LoadStateHolder(EHStateHolder ReloadState)
    {
        base.LoadStateHolder(ReloadState);
        specialEffectStateHolder = ReloadState as SpecialEffectStateHolder;
        r_AfterEffectTrailingData = specialEffectStateHolder.AfterEffectTrailingData;
        
        foreach (SpriteRenderer Sprite in AfterEffectSprites)
        {
            Sprite.gameObject.SetActive(r_IsActive);
            if (r_IsActive)
            {
                Sprite.flipX = AssociatedSpriteRenderer.flipX;
            }
        }
        OutlineSprite.gameObject.SetActive(r_IsActive);
        if (r_IsActive)
        {
            OutlineSprite.transform.SetParent(r_EffectManagerComponent.GetAssociatedActor().transform);
            OutlineSprite.transform.localPosition = Vector3.zero;
            OutlineSprite.flipX = AssociatedSpriteRenderer.flipX;
        }
        else
        {
            OutlineSprite.transform.SetParent(null);
        }
    }
}
