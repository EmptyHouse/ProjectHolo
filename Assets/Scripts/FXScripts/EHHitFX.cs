using System.Collections.Generic;
using EmptyHouseGames.ProjectHolo.Animation;
using EmptyHouseGames.ProjectHolo.Characters;
using UnityEngine;
using EmptyHouseGames.ProjectHolo.Network;

namespace EmptyHouseGames.ProjectHolo.SpecialFX
{
    public enum EHitFXType
    {
        HitConfirm,
        HitBlocked,
        TechEffect,
        JumpEffect,
        PushBlock,
        SuperEffect,
        Dash,
        GuraSplash,
    }

    public class EHHitFX : EHSpawnableActor
    {
        private int GameFXLayer;// Should make these serialized...
        private int DefaultLayer;
        [SerializeField] private List<FAnimProperties> FXClips = new List<FAnimProperties>();
        [SerializeField] private SpriteRenderer FXSprite;

        private class HitFXStateHolder : ActorStateHolder
        {
            public int Layer;
        }

        private HitFXStateHolder hitFXStateHolder;

        protected override void Awake()
        {
            base.Awake();
            GameFXLayer = LayerMask.NameToLayer("GameFX");
            DefaultLayer = LayerMask.NameToLayer("Default");
            hitFXStateHolder = actorStateHolder as HitFXStateHolder;
        }

        protected override SceneComponentState InitializeActorStateHolder()
        {
            return new HitFXStateHolder();
        }

        protected void OnValidate()
        {
            if (!Application.isEditor) return;
            foreach (FAnimProperties AnimProperty in FXClips)
            {
                if (AnimProperty.Clip)
                    AnimProperty.ClipHash = Animator.StringToHash(AnimProperty.Clip.name);
            }
        }

        public override void OnSpawned()
        {
            base.OnSpawned();
            r_ZRotation = 0;
        }

        public override void OnDespawned()
        {
            base.OnDespawned();
            FXSprite.transform.localScale = Vector3.one;
            FXSprite.color = Color.white;
        }

        public void StartHitFX(EHitFXType HitFXType, bool ShouldFlip = false)
        {
            int FXIndex = (int) HitFXType;
            if (FXIndex >= FXClips.Count)
            {
                Debug.LogWarning("Invalid parameter...");
                return;
            }
            FAnimProperties FXClip = FXClips[FXIndex];
            ActorStateMachine.PlayState(FXClip.ClipHash);
            r_Scale = new FVector2(ShouldFlip ? -1 : 1, 1);
            switch (HitFXType)
            {
                case EHitFXType.JumpEffect:
                    FXSprite.gameObject.layer = DefaultLayer;
                    break;
                default:
                    FXSprite.gameObject.layer = GameFXLayer;
                    break;
            }
        }
    
        // Called by the animator and will tell us to destroy our effect. This will have to be replaced by a spawnpool that will play nicely with rollback
        public void OnFXAnimationComplete()
        {
            DespawnMe();
        }

        [System.Serializable]
        private class FAnimProperties
        {
            public EHState Clip;
            [HideInInspector, SerializeField] 
            public int ClipHash;
        }

        #region rollback state
        protected override System.Type BinaryStateType => typeof(HitFXStateHolder);

        protected override void WriteStateFields(EHStateWriter Writer)
        {
            base.WriteStateFields(Writer);
            // The layer lives on the sprite's GameObject, so it is saved from there
            Writer.Write(FXSprite.gameObject.layer, "Layer");
        }

        protected override void ReadStateFields(EHStateReader Reader)
        {
            base.ReadStateFields(Reader);
            hitFXStateHolder.Layer = Reader.ReadInt();
        }

        protected override void ApplyLoadedState()
        {
            base.ApplyLoadedState();
            if (sceneComponentState is HitFXStateHolder Loaded) FXSprite.gameObject.layer = Loaded.Layer;
        }
        #endregion rollback state

        // Legacy holder path. Not used while UsesBinaryState is true; removed when the migration is finished
public override EHStateHolder SaveStateHolder()
        {
            base.SaveStateHolder();
            hitFXStateHolder.Layer = FXSprite.gameObject.layer;
            return hitFXStateHolder;
        }

        public override void LoadStateHolder(EHStateHolder ReloadedState)
        {
            base.LoadStateHolder(ReloadedState);
            hitFXStateHolder = ReloadedState as HitFXStateHolder;
            FXSprite.gameObject.layer = hitFXStateHolder.Layer;
        }
    }

}