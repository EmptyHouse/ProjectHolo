using UnityEngine;

namespace EmptyHouseGames.ProjectHolo.CharacterComponent
{
    public class EHMovementComponentBase : EHActorComponent, ITickable, ISerializable
    {
        class MovementStateHolder : EHStateHolder
        {
            public bool IsInAir;
        }
        #region const variables
        private static readonly int Anim_IsInAir = Animator.StringToHash("IsInAir");
        #endregion

        private MovementStateHolder movementStateHolder;

        public bool r_IsInAir
        {
            get => movementStateHolder.IsInAir;
            set => movementStateHolder.IsInAir = value;
        }

        protected override void Awake()
        {
            base.Awake();
            movementStateHolder = new MovementStateHolder();
        }

        public void Tick()
        {
            float YPosition = GetActorPosition().Y;
            if (r_IsInAir != YPosition > 0f)
            {
                r_IsInAir = YPosition > 0f;
                AssociatedActor.ActorStateMachine?.SetBool(Anim_IsInAir, r_IsInAir);
            }
        }

        public MonoBehaviour BaseBehaviour => this;
        public EHStateHolder SaveStateHolder()
        {
            return movementStateHolder;
        }

        public void LoadStateHolder(EHStateHolder ReloadState)
        {
            movementStateHolder = ReloadState as MovementStateHolder;
        }
    }
}
