using System.Collections.Generic;

namespace ProjectHolo.AIBehaviour
{
    public enum ENodeStatus
    {
        Failure,
        Success,
        Running,
    }
    public class EHAINode
    {
        public List<EHAINode> Children;
        public ENodeStatus NodeStatus { get; private set; }
    }
}