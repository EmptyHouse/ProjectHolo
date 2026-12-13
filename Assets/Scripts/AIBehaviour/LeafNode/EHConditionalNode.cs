using System;

namespace ProjectHolo.AIBehaviour.LeafNode
{
    /// <summary>Succeeds when the condition is true, fails otherwise. Never runs over several frames.</summary>
    public class EHConditionalNode : EHLeafNode
    {
        private readonly Func<EHAIContext, bool> Condition;

        public EHConditionalNode(string Name, Func<EHAIContext, bool> Condition) : base(Name)
        {
            this.Condition = Condition;
        }

        protected override ENodeStatus OnTick(EHAIContext Context)
        {
            return Condition(Context) ? ENodeStatus.Success : ENodeStatus.Failure;
        }
    }
}
