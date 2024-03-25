using System.Collections;
using System.Collections.Generic;
using EmptyHouseGames.AIBehaviour;
using UnityEngine;

public class EHAISelectorNode : EHAIBehaviourNode
{
    public override ENodeState Evaluate()
    {
        foreach (EHAIBehaviourNode Node in Children)
        {
            switch (Node.Evaluate())
            {
                case ENodeState.Failure: break;
                case ENodeState.Running: return ENodeState.Running;
                case ENodeState.Success: return ENodeState.Success;
            }
        }

        return ENodeState.Failure;
    }
}
