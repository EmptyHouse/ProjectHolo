using System.Collections;
using System.Collections.Generic;
using EmptyHouseGames.ProjectHolo;
using UnityEngine;

[RequireComponent(typeof(EHCharacterAnimator))]
public class EHBaseActor : EHSceneComponent, ITickable
{
    public enum EActorTimeState
    {
        None,
        Frozen // When an actor is hit we can set the timescale to 0.
    }

    protected class ActorState : SceneComponentState
    {
        public float ActorTimeScale = 1;
        public int FrozenFrames;
        public EActorTimeState CurrentState;
    }
    protected ActorState actorState;
    public float r_ActorTimeScale { get { return actorState.ActorTimeScale; } set { actorState.ActorTimeScale = value; } }
    public float r_ActorDeltaTime { get { return EHTime.DeltaTime * r_ActorTimeScale; } }

    public EHCharacterAnimator CharacterAnimator { get; private set; }

    #region monobehaviour methods
    protected override void Awake()
    {
        base.Awake();
        CharacterAnimator = GetComponent<EHCharacterAnimator>();
        actorState = (ActorState)InitializeActorStateHolder();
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
    #endregion serialization overrides

    #region tickable overrides
    public MonoBehaviour BaseBehaviour { get { return this; } }
    public virtual void Tick()
    {
        switch(actorState.CurrentState)
        {
            case EActorTimeState.Frozen:
                UpdateHitFreezeLogic();
                break;
            default: break;
        }
    }

    public List<ITickable> GetAllTickComponents()
    {
        List<ITickable> AllTickableComponents = new List<ITickable>();
        foreach (MonoBehaviour component in GetComponentsInChildren<MonoBehaviour>())
        {
            if (component is ITickable tickable)
            {
                AllTickableComponents.Add(tickable);
            }
        }
        return AllTickableComponents;
    }
    #endregion tickable overrides

    public void ApplyHitFreeze(int FramesToFreeze)
    {
        if (FramesToFreeze == 0) return;
        actorState.FrozenFrames = FramesToFreeze;
        SetActorTimeState(EActorTimeState.Frozen);
    }

    private void UpdateHitFreezeLogic()
    {
        if (actorState.FrozenFrames <= 1)
        {
            --actorState.FrozenFrames;
            SetActorTimeState(EActorTimeState.None);
        }
        else if (actorState.FrozenFrames > 1)
        {
            --actorState.FrozenFrames;
        }
    }

    public void SetActorTimeState(EActorTimeState ActorTimeState)
    {
        if (actorState.CurrentState == ActorTimeState)
        {
            return;
        }
        actorState.CurrentState = ActorTimeState;
        switch (ActorTimeState)
        {
            case EActorTimeState.None: actorState.ActorTimeScale = 1.0f;
                break;
            case EActorTimeState.Frozen: actorState.ActorTimeScale = 0.0f;
                break;
        }
    }

    public EHWorldTimeManager GetWorldTimeManager()
    {
        if (EHGameInstance.Instance.GameMode)
        {

        }
        return null;
    }
}