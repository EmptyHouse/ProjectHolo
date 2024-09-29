using System;
using System.Collections;
using System.Collections.Generic;
using EmptyHouseGames.ProjectHolo;
using EmptyHouseGames.ProjectHolo.Core;
using UnityEngine;

public class EHActor : EHSceneComponent
{
    protected class ActorState : SceneComponentState
    {
        public float ActorTimeScale = 1;
        public EHActor Owner;
    }
    
    protected ActorState actorState;
    
    public float r_ActorTimeScale 
    { 
        get => actorState.ActorTimeScale;
        private set => actorState.ActorTimeScale = value;
    }
    
    // Set upon character creation. Does not need to be serialized
    private EHActor r_Owner
    {
        get => actorState.Owner;
        set => actorState.Owner = value;
    }
    
    public float ActorDeltaTime => EHTime.DeltaTime * r_ActorTimeScale;
    public EHStateMachine ActorStateMachine { get; private set; }
    public EHPhysics2D ActorPhysics { get; private set; }
    public EHEffectManagerComponent EffectManagerComponent { get; private set; }
    public SpriteRenderer SpriteComponent { get; private set; }
    public EHAudioActorComponent AudioActorComponent { get; private set; }
    public EHDamageableComponent DamageComponent { get; private set; }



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
        
        actorState = (ActorState) sceneComponentState;

        r_Owner = this;
        r_Position = transform.position;
        r_Scale = transform.localScale;
        r_ZRotation = transform.eulerAngles.z;
    }

    #endregion monobehaviour methods

    public void SetActorTimeScale(float ActorTimeScale)
    {
        this.r_ActorTimeScale = ActorTimeScale;
    }
    // This will default to our ActorState. If we need to save more information override this function and return a new state of type ActorState
    protected override SceneComponentState InitializeActorStateHolder()
    {
        return new ActorState();
    }

    #region serialization overrides
    public override EHStateHolder SaveStateHolder()
    {
        return actorState;
    }

    public override void LoadStateHolder(EHStateHolder ReloadedState)
    {
        base.LoadStateHolder(ReloadedState);
        actorState = (ActorState)ReloadedState;
        transform.position = actorState.Position;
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
    
    // Creates a new actor and sets this actor as the owner
    public T CreateActor<T>(T Actor, FVector2 Position) where T : EHActor
    {
        return EHGameInstance.InstantiateActor<T>(Actor, Position, this);
    }
    
    // Spawns a new actor and sets this actor as the owner
    public T SpawnActor<T>(T Actor, FVector2 Position) where T : EHSpawnableActor
    {
        return EHGameInstance.Instance.SpawnPoolManager.SpawnObject<T>(Actor, Position, this);
    }
    #endregion tickable overrides

    public EHWorldTimeManager GetWorldTimeManager()
    {
        if (EHGameInstance.Instance.GameMode)
        {
            
        }
        return null;
    }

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