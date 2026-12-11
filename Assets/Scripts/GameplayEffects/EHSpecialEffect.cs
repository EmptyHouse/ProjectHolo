using System;
using System.Collections.Generic;
using UnityEngine;
using EmptyHouseGames.ProjectHolo.Network;

using EmptyHouseGames.ProjectHolo.Animation;
using EmptyHouseGames.ProjectHolo.CharacterComponent;
using EmptyHouseGames.ProjectHolo.Characters;
using EmptyHouseGames.ProjectHolo.Managers;

namespace EmptyHouseGames.ProjectHolo.GameplayEffects
{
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
            public int CurrentSpriteIndex;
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

        private int r_CurrentSpriteIndex
        {
            get => specialEffectStateHolder.CurrentSpriteIndex;
            set => specialEffectStateHolder.CurrentSpriteIndex = value;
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
                r_AfterEffectTrailingData = new FAfterEffectTrailingData[AfterEffectSprites.Count];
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
        
            // FAfterEffectTrailingData TrailingData = new FAfterEffectTrailingData()
            // {
            //     LocalScale = r_EffectManagerComponent.GetActorLocalScale(),
            //     Position = r_EffectManagerComponent.GetActorPosition(),
            //     Sprite = AssociatedSpriteRenderer.sprite,
            // };
            // for (int i = 0; i < AfterEffectSprites.Count; ++i)
            // {
            //     int Offset = EHMath.Mod(CurrentFrame - DelayBetweenSprites * (i + 1), r_AfterEffectTrailingData.Length);
            //
            //     AfterEffectSprites[i].sprite = r_AfterEffectTrailingData[Offset].Sprite;
            //     AfterEffectSprites[i].transform.position = r_AfterEffectTrailingData[Offset].Position;
            //     AfterEffectSprites[i].transform.localScale = r_AfterEffectTrailingData[Offset].LocalScale;
            // }
            if (r_FramesPassed++ % DelayBetweenSprites == 0) UpdateNextTrailingEffectSprite();

            OutlineSprite.sprite = AssociatedSpriteRenderer.sprite;
        }

        private void UpdateNextTrailingEffectSprite()
        {
            FAfterEffectTrailingData TrailingData = new FAfterEffectTrailingData()
            {
                LocalScale = r_EffectManagerComponent.GetActorLocalScale(),
                Position = r_EffectManagerComponent.GetActorPosition(),
                Sprite = AssociatedSpriteRenderer.sprite,
            };
            SpriteRenderer Sprite = AfterEffectSprites[r_CurrentSpriteIndex];
            Sprite.sprite = TrailingData.Sprite;
            Sprite.transform.position = TrailingData.Position;
            Sprite.transform.localScale = TrailingData.LocalScale;
            r_AfterEffectTrailingData[r_CurrentSpriteIndex++] = TrailingData;
            r_CurrentSpriteIndex = r_CurrentSpriteIndex % AfterEffectSprites.Count;
        }

        public override void OnBeginEffect()
        {
            base.OnBeginEffect();
            r_IsActive = true;
            CachedStateId = CachedAnimator.GetCurrentAnimationId();
            FAfterEffectTrailingData TrailingData = new FAfterEffectTrailingData()
            {
                LocalScale = r_EffectManagerComponent.GetActorLocalScale(),
                Position = r_EffectManagerComponent.GetActorPosition(),
                Sprite = AssociatedSpriteRenderer.sprite,
            };
        
            foreach (SpriteRenderer Sprite in AfterEffectSprites)
            {
                Sprite.gameObject.SetActive(true);
                Sprite.sprite = TrailingData.Sprite;
                Sprite.transform.position = TrailingData.Position;
                Sprite.transform.localScale = TrailingData.LocalScale;
            }

            OutlineSprite.gameObject.SetActive(true);
            OutlineSprite.sortingOrder = 1;
            OutlineSprite.flipX = AssociatedSpriteRenderer.flipX;
            OutlineSprite.transform.SetParent(r_EffectManagerComponent.GetAssociatedActor().transform);
            OutlineSprite.transform.localPosition = FVector2.Zero;
            OutlineSprite.transform.localScale = Vector3.one;
            OutlineSprite.sprite = TrailingData.Sprite;
            r_CurrentSpriteIndex = 0;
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

        #region rollback state
        protected override System.Type BinaryStateType => typeof(SpecialEffectStateHolder);

        protected override void WriteStateFields(EHStateWriter Writer)
        {
            base.WriteStateFields(Writer);
            // AssociatedSpriteRenderer and CachedStateMachine are caches of the owning actor, rebuilt in ApplyLoadedState
            Writer.Write(specialEffectStateHolder.CachedStateId, "CachedStateId");
            Writer.Write(specialEffectStateHolder.CurrentSpriteIndex, "CurrentSpriteIndex");
            Writer.Write(specialEffectStateHolder.IsActive, "IsActive");
            // The trail is visual only. Its positions are saved so the trail comes back where it was; the sprites are
            // assets and are taken from the actor when the state is applied
            int TrailCount = r_AfterEffectTrailingData?.Length ?? 0;
            Writer.WriteCount(TrailCount, "AfterEffectTrailingData");
            for (int i = 0; i < TrailCount; ++i)
            {
                Writer.Write(r_AfterEffectTrailingData[i].LocalScale, "AfterEffectTrailingData");
                Writer.Write(r_AfterEffectTrailingData[i].Position, "AfterEffectTrailingData");
            }
        }

        protected override void ReadStateFields(EHStateReader Reader)
        {
            base.ReadStateFields(Reader);
            specialEffectStateHolder.CachedStateId = Reader.ReadInt();
            specialEffectStateHolder.CurrentSpriteIndex = Reader.ReadInt();
            specialEffectStateHolder.IsActive = Reader.ReadBool();
            int TrailCount = Reader.ReadCount();
            int LiveCount = r_AfterEffectTrailingData?.Length ?? 0;
            for (int i = 0; i < TrailCount; ++i)
            {
                FVector2 LocalScale = Reader.ReadVector2();
                FVector2 Position = Reader.ReadVector2();
                if (i >= LiveCount) continue;
                r_AfterEffectTrailingData[i].LocalScale = LocalScale;
                r_AfterEffectTrailingData[i].Position = Position;
            }
        }

        protected override void ApplyLoadedState()
        {
            base.ApplyLoadedState();
            EHActor Actor = r_EffectManagerComponent != null ? r_EffectManagerComponent.GetAssociatedActor() : null;
            if (Actor)
            {
                AssociatedSpriteRenderer = Actor.SpriteComponent;
                CachedAnimator = Actor.ActorStateMachine;
            }
            if (ShowFadedAfterEffect)
            {
                for (int i = 0; i < AfterEffectSprites.Count; ++i)
                {
                    SpriteRenderer Sprite = AfterEffectSprites[i];
                    Sprite.gameObject.SetActive(r_IsActive);
                    if (!r_IsActive || !AssociatedSpriteRenderer) continue;
                    r_AfterEffectTrailingData[i].Sprite = AssociatedSpriteRenderer.sprite;
                    Sprite.flipX = AssociatedSpriteRenderer.flipX;
                    Sprite.sprite = r_AfterEffectTrailingData[i].Sprite;
                    Sprite.transform.position = r_AfterEffectTrailingData[i].Position;
                    Sprite.transform.localScale = r_AfterEffectTrailingData[i].LocalScale;
                }
            }
            OutlineSprite.gameObject.SetActive(r_IsActive);
            if (r_IsActive && Actor)
            {
                OutlineSprite.transform.SetParent(Actor.transform);
                OutlineSprite.transform.localPosition = Vector3.zero;
                OutlineSprite.flipX = AssociatedSpriteRenderer.flipX;
            }
            else
            {
                OutlineSprite.transform.SetParent(null);
            }
        }
        #endregion rollback state

        // Legacy holder path. Not used while UsesBinaryState is true; removed when the migration is finished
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
            // Copy so the live game never writes into the saved state we loaded from
            r_AfterEffectTrailingData = (FAfterEffectTrailingData[])specialEffectStateHolder.AfterEffectTrailingData?.Clone();
        
            for (int i = 0; i < AfterEffectSprites.Count; ++i)
            {
                SpriteRenderer Sprite = AfterEffectSprites[i];
                Sprite.gameObject.SetActive(r_IsActive);
                if (r_IsActive)
                {
                    FAfterEffectTrailingData TrailData = r_AfterEffectTrailingData[i];
                    Sprite.flipX = AssociatedSpriteRenderer.flipX;
                    Sprite.sprite = TrailData.Sprite;
                    Sprite.transform.position = TrailData.Position;
                    Sprite.transform.localScale = TrailData.LocalScale;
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
}