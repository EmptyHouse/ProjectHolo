using System;

namespace ProjectHolo.AIBehaviour.LeafNode
{
    public class EHConditionalNode : EHLeafNode
    {
        public Func<bool> ConditionalEvent;

        public override ENodeStatus ProcessNode()
        {
            bool Success = ConditionalEvent.Invoke();
            return Success ? ENodeStatus.Success : ENodeStatus.Failure;
        }
    }
}