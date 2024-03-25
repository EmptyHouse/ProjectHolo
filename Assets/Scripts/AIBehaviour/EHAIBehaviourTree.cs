using Unity.VisualScripting;
using UnityEngine;

namespace EmptyHouseGames.AIBehaviour
{
    public class EHAIBehaviourTree : MonoBehaviour, ITickable
    {
        [SerializeField] private EHAIBehaviourNode RootNode;

        public void Tick()
        {
            RootNode.Evaluate();
        }

        public MonoBehaviour BaseBehaviour => this;
    }

}
