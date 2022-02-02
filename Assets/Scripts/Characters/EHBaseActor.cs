using System.Collections;
using System.Collections.Generic;
using EmptyHouseGames.ProjectHolo;
using UnityEngine;

[RequireComponent(typeof(EHCharacterAnimator))]
public class EHBaseActor : MonoBehaviour, ITickable, ISerializable
{
    public enum EActorTimeState
    {
        None,
        Frozen // When an actor is hit we can set the timescale to 0.
    }

    protected class ActorState : EHStateHolder
    {
        public FVector2 Position;
        public FVector2 LocalScale;
        public float ZRotation;
        public float ActorTimeScale = 1;
        public bool IsActive;
        public int FrozenFrames;
        public EActorTimeState CurrentState;
    }
    protected ActorState actorState;
    public float ActorTimeScale { get { return actorState.ActorTimeScale; } set { actorState.ActorTimeScale = value; } }
    public float ActorDeltaTime { get { return EHTime.DeltaTime * ActorTimeScale; } }
    public FVector2 Position { get { return actorState.Position; } set { actorState.Position = value; transform.position = value; } }
    public FVector2 LocalScale { get { return actorState.LocalScale; } set { actorState.LocalScale = value; transform.localScale = new Vector3(value.X, value.Y, 1); } }
    public float ZRotation { get { return actorState.ZRotation; } set { actorState.ZRotation = value; transform.rotation = Quaternion.Euler(0, 0, value); }}
    public bool IsActive { get { return actorState.IsActive;  }  set { actorState.IsActive = value; gameObject.SetActive(value); } }

    public EHCharacterAnimator CharacterAnimator { get; private set; }

    #region monobehaviour methods
    protected virtual void Awake()
    {
        CharacterAnimator = GetComponent<EHCharacterAnimator>();
        actorState = InitializeActorStateHolder();
        Position = transform.position;
        LocalScale = transform.localScale;
        ZRotation = transform.eulerAngles.z;
    }
    #endregion monobehaviour methods

    public void SetActorTimeScale(float ActorTimeScale)
    {
        this.ActorTimeScale = ActorTimeScale;
    }
    // This will default to our ActorState. If we need to save more information override this function and return a new state of type ActorState
    protected virtual ActorState InitializeActorStateHolder()
    {
        return new ActorState();
    }

    #region serialization overrides
    public virtual EHStateHolder SaveStateHolder()
    {
        return actorState;
    }

    public virtual void LoadStateHolder(EHStateHolder ReloadedState)
    {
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