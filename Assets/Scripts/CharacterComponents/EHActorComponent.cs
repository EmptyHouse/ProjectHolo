using UnityEngine;

using EmptyHouseGames.ProjectHolo.Characters;
using EmptyHouseGames.ProjectHolo.Core;
using EmptyHouseGames.ProjectHolo.Managers;

namespace EmptyHouseGames.ProjectHolo.CharacterComponent
{
    /// <summary>
    /// This will be a component that is attached to an EHActor. This will give us access to time scale and other components attached to
    /// the Actor
    /// </summary>
    [RequireComponent(typeof(EHActor))]
    public abstract class EHActorComponent : MonoBehaviour
    {
        /// <summary>
        /// Rollback id, set by EHGameSerializationManager when this is registered (its index in the registration list).
        /// Saved state refers to this object by this id. -1 while not registered.
        /// </summary>
        public int SimId { get; set; } = -1;

        // The associated actor. 
        protected EHActor AssociatedActor;
        public float ActorDeltaTime => AssociatedActor.ActorDeltaTime;
        
    
        #region monobehaviour methods
        protected virtual void Awake()
        {
            AssociatedActor = GetComponent<EHActor>();
            if (AssociatedActor == null)
            {
                Debug.LogWarning("Component Missing Type Actor");
            }
        }
        #endregion monobehaivour methods
    
        public void SetActorPosition(FVector2 NewPosition)
        {
            AssociatedActor.r_Position = NewPosition;
        }
    
        public FVector2 GetActorPosition()
        {
            return AssociatedActor.r_Position;
        }
    
        public FVector2 GetActorLocalScale()
        {
            return AssociatedActor.r_Scale;
        }
    
        public void SetActorLocalScale(FVector2 LocalScale)
        {
            AssociatedActor.r_Scale = LocalScale;
        }
    
        public void SetActorZRotation(float ZDegrees)
        {
            AssociatedActor.r_ZRotation = ZDegrees;
        }
    
        public float GetActorZRotation()
        {
            return AssociatedActor.r_ZRotation;
        }
        
        public void SetActorTimeScale(float ActorTimeScale)
        {
            AssociatedActor.SetActorTimeScale(ActorTimeScale);
        }
    
        public EHActor GetAssociatedActor()
        {
            return AssociatedActor;
        }
    
        public EHActor GetActorOwner()
        {
            return AssociatedActor.GetOwner();
        }
    
        public float GetActorTimeScale()
        {
            return AssociatedActor.r_ActorTimeScale;
        }
    
        public bool GetIsActorActive()
        {
            return AssociatedActor.r_IsActive;
        }
    
        public T GetGameMode<T>() where T : EHBaseGameMode
        {
            return EHGameInstance.Instance.GameMode as T;
        }
    }
}

