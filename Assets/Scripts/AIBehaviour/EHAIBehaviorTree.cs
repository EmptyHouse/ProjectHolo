namespace ProjectHolo.AIBehaviour
{
    public enum EAIParamType
    {
        Bool,
        Int,
        Float,
    }
    
    public class EHAIParams
    {
        public string ParaType;
        public float Value;
    }
    
    public class EHAIBehaviorTreeData
    {
        public string NodeId;
        public string NodeType;
        public string[] Children;
        public EHAIParams[] Params;
    }
    
    public class EHAIBehaviorTree : EHAINode
    {
        public EHAINode RootNode;

        public override ENodeStatus ProcessNode()
        {
            ENodeStatus RootStatus = RootNode.ProcessNode();
            return RootStatus;
        }
    }
}