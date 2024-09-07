using ProjectHolo.AIBehaviour;
using UnityEngine;

public class EHAIController2_0 : EHBaseController
{
    protected EHAIBehaviorTree BehaviorTree;
    
    public override void Tick()
    {
        base.Tick();
        BehaviorTree.ProcessNode();
    }

    protected virtual void InitializeBehaviorTree()
    {
        
    }
}
