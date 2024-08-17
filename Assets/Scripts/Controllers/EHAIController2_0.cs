using ProjectHolo.AI;

public class EHAIController2_0 : EHBaseController
{
    private EHAIBehaviorTree BehaviorTreeInstance;
    
    public void ApplyAIStateMachine(EHAIBehaviorTree BehaviorTreePrefab)
    {
        BehaviorTreeInstance = Instantiate(BehaviorTreePrefab);
        BehaviorTreeInstance.InitializeBehaviorTree(this);
    }

    public override void Tick()
    {
        base.Tick();
    }
}
