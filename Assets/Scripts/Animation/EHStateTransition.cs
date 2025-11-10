using UnityEngine;

namespace EmptyHouseGames.ProjectHolo.Animation
{
    /// <summary>
    /// Essentially acts as a group of states. For example, this can function as an attack state and then determine which attack is appropriate afterward
    /// </summary>
    [CreateAssetMenu(fileName = "TransitionState", menuName = "StateMachine/TransitionState", order = 1)]
    public class EHStateTransition : EHState
    {
        protected override void Awake()
        {
            base.Awake();
            StateType = EStateType.StateTransition;
        }
    }
}

