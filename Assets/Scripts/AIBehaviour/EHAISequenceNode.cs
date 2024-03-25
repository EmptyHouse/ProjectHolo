using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace EmptyHouseGames.AIBehaviour
{
    public class EHAISequenceNode : EHAIBehaviourNode
    {
        public override ENodeState Evaluate()
        {
            bool IsStateRunning = false;
            foreach (EHAIBehaviourNode Node in Children)
            {
                switch (Node.Evaluate())
                {
                    case ENodeState.Failure:
                        return ENodeState.Failure;
                    case ENodeState.Success:
                        break;
                    case ENodeState.Running:
                        IsStateRunning = true;
                        break;
                }
            }
            return IsStateRunning ? ENodeState.Running : ENodeState.Success;
        }
    }
}

