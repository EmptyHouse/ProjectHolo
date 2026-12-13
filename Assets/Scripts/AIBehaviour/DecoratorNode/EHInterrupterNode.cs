using System;

namespace ProjectHolo.AIBehaviour.DecoratorNode
{
    /// <summary>
    /// Runs the child only while the condition holds. The condition is checked every tick, before the child; when it
    /// stops holding, the child is aborted and this node fails. Use it for long actions that should stop as soon as
    /// the situation changes, e.g. "walk forward while the opponent is far away".
    /// </summary>
    public class EHInterrupterNode : EHDecoratorNode
    {
        private readonly Func<EHAIContext, bool> Condition;

        public EHInterrupterNode(string Name, Func<EHAIContext, bool> Condition, EHAINode Child) : base(Name, Child)
        {
            this.Condition = Condition;
        }

        protected override ENodeStatus OnTick(EHAIContext Context)
        {
            if (!Condition(Context))
            {
                Child.Abort(Context);
                return ENodeStatus.Failure;
            }
            return Child.Tick(Context);
        }
    }
}
