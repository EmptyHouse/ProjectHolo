using UnityEngine;
using EmptyHouseGames.ProjectHolo.Network;

namespace EmptyHouseGames.ProjectHolo.CharacterComponent
{
    public class EHMovementComponentBase : EHActorComponent, ITickable, ISerializable
    {
        class MovementStateHolder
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

        public void WriteState(EHStateWriter Writer)
        {
            Writer.Write(movementStateHolder.IsInAir, "IsInAir");
        }

        public void ReadState(EHStateReader Reader)
        {
            movementStateHolder.IsInAir = Reader.ReadBool();
        }
    }
}
