using UnityEngine;

namespace ProjectHolo.AIBehaviour.DecoratorNode
{
    public abstract class EHDecoratorNode : EHAINode
    {
        public override void OnBeginNodeProcess(EHBlackboard Context)
        {
            base.OnBeginNodeProcess(Context);
            if (Children.Count == 0)
            {
                Debug.LogError($"[AI] Decorator Node Must Have At Least One Child");
                return;
            }
            SetActiveChild(0);
        }

        public override void OnEndNodeProcess()
        {
            base.OnEndNodeProcess();
            SetActiveChild(-1);
        }

        public override void AddChild(EHAINode Node)
        {
            if (Children.Count >= 1)
            {
                Debug.LogWarning("Decorator Node Types should now include more than one Child");
                return;
            }

            Children.Add(Node);
        }
    }
}