using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

using EmptyHouseGames.ProjectHolo.Animation;
using EmptyHouseGames.ProjectHolo.Audio;
using EmptyHouseGames.ProjectHolo.CharacterComponent;
using EmptyHouseGames.ProjectHolo.Hitbox;
using EmptyHouseGames.ProjectHolo.Managers;
using EmptyHouseGames.ProjectHolo.Network;
using EmptyHouseGames.ProjectHolo.Physics;

namespace EmptyHouseGames.ProjectHolo.Characters
{
    public class EHActor : EHSceneComponent
    {
        public UnityAction<bool> OnActorEnabled;
        
        protected class ActorStateHolder : SceneComponentState
        {
            public float ActorTimeScale = 1;
            public EHActor Owner;
        }
        
        protected ActorStateHolder actorStateHolder;
        
        public float r_ActorTimeScale 
        { 
            get => actorStateHolder.ActorTimeScale;
            private set => actorStateHolder.ActorTimeScale = value;
        }
        
        // Set upon character creation. Does not need to be serialized
        private EHActor r_Owner
        {
            get => actorStateHolder.Owner;
            set => actorStateHolder.Owner = value;
        }
        
        public float ActorDeltaTime => EHTime.DeltaTime * r_ActorTimeScale;
        public EHStateMachine ActorStateMachine { get; private set; }
        public EHPhysics2D ActorPhysics { get; private set; }
        public EHEffectManagerComponent EffectManagerComponent { get; private set; }
        public SpriteRenderer SpriteComponent { get; private set; }
        public EHAudioActorComponent AudioActorComponent { get; private set; }
        public EHDamageableComponent DamageComponent { get; private set; }
        public EHHitboxComponent HitboxComponent { get; private set; }
        // The simulation tick (EHGameState.r_SimulationTick) this actor was created on. Used by rollback to destroy
        // actors that did not exist yet at the frame we are rolling back to.
        public int TickCreated { get; private set; }



        #region monobehaviour methods
        protected override void Awake()
        {
            base.Awake();
            ActorStateMachine = GetComponent<EHStateMachine>();
            EffectManagerComponent = GetComponent<EHEffectManagerComponent>();
            SpriteComponent = GetComponentInChildren<SpriteRenderer>();
            ActorPhysics = GetComponent<EHPhysics2D>();
            AudioActorComponent = GetComponent<EHAudioActorComponent>();
            DamageComponent = GetComponent<EHDamageableComponent>();
            HitboxComponent = GetComponent<EHHitboxComponent>();
            AddHitboxComponent();
            
            actorStateHolder = (ActorStateHolder) sceneComponentState;

            r_Owner = this;
            r_Position = transform.position;
            r_Scale = transform.localScale;
            r_ZRotation = transform.eulerAngles.z;

            TickCreated = EHGameInstance.Instance.GameState.r_SimulationTick;
        }

        #endregion monobehaviour methods

        protected virtual void AddHitboxComponent()
        {
            if (HitboxComponent)
                EHGameInstance.Instance.HitboxManager.AddHitboxComponent(HitboxComponent);
        }

        public void SetActorTimeScale(float ActorTimeScale)
        {
            this.r_ActorTimeScale = ActorTimeScale;
        }
        // This will default to our ActorState. If we need to save more information override this function and return a new state of type ActorState
        protected override SceneComponentState InitializeActorStateHolder()
        {
            return new ActorStateHolder();
        }

        #region serialization overrides
        protected override System.Type BinaryStateType => typeof(ActorStateHolder);

        protected override void WriteStateFields(EHStateWriter Writer)
        {
            base.WriteStateFields(Writer);
            Writer.Write(actorStateHolder.ActorTimeScale, "ActorTimeScale");
            Writer.WriteRef(actorStateHolder.Owner, "Owner");
        }

        protected override void ReadStateFields(EHStateReader Reader)
        {
            base.ReadStateFields(Reader);
            actorStateHolder.ActorTimeScale = Reader.ReadFloat();
            actorStateHolder.Owner = Reader.ReadRef<EHActor>();
        }

        public override EHStateHolder SaveStateHolder()
        {
            return actorStateHolder;
        }

        public override void LoadStateHolder(EHStateHolder ReloadedState)
        {
            base.LoadStateHolder(ReloadedState);
            actorStateHolder = ReloadedState as ActorStateHolder;
        }

        public EHActor GetOwner() => r_Owner;

        // This should only be set upon actor creation
        public virtual void SetOwner(EHActor Owner)
        {
            r_Owner = Owner;
        }
        #endregion serialization overrides

        #region tickable overrides
        public MonoBehaviour BaseBehaviour => this;
        public List<ITickable> GetAllTickComponents()
        {
            List<ITickable> AllTickableComponents = new List<ITickable>();
            foreach (MonoBehaviour Component in GetComponentsInChildren<MonoBehaviour>())
            {
                if (Component is ITickable Tickable)
                {
                    AllTickableComponents.Add(Tickable);
                }
            }
            return AllTickableComponents;
        }
        
        // Spawns a new actor and sets this actor as the owner
        public T SpawnActor<T>(T Actor, FVector2 Position) where T : EHSpawnableActor
        {
            return EHGameInstance.Instance.SpawnPoolManager.SpawnObject<T>(Actor, Position, this);
        }
        #endregion tickable overrides

        public virtual float GetActorAttackDirection()
        {
            return r_Scale.X;
        }

        #region audio methods

        public void OnPlayAudioById(string AudioId)
        {
            AudioActorComponent?.PlayAudioClipById(AudioId);
        }

        public void OnPlayAudio(EHAudioSoundFX AudioFX)
        {
            AudioActorComponent?.PlayAudioClip(AudioFX);
        }

        public void OnStopAudio()
        {
            AudioActorComponent?.StopAudio();
        }
        #endregion audio methods
    }
}
