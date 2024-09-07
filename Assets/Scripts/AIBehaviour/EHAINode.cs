using System.Collections.Generic;
using UnityEngine;

namespace ProjectHolo.AIBehaviour
{
    public enum ENodeStatus
    {
        Failure,
        Success,
        Running,
    }
    public abstract class EHAINode
    {
        public string NodeId; // For Debugging
        public List<EHAINode> Children;
        public ENodeStatus NodeStatus { get; private set; }
        public EHAINode ActiveChild { get; private set; }
        public int ActiveChildIndex { get; private set; }
        public EHBlackboard Context;

        public virtual void OnBeginNodeProcess(EHBlackboard Context)
        {
            this.Context = Context;
        }

        public virtual void OnEndNodeProcess()
        {
            
        }

        public abstract ENodeStatus ProcessNode();

        public virtual void AddChild(EHAINode Node)
        {
            Debug.LogWarning("No Child Should be added to this type of AINode");
        }

        public void SetActiveChild(int ChildIndex)
        {
            EHAINode NewNode;
            if (ChildIndex < 0 && ChildIndex >= Children.Count)
            {
                NewNode = null;
            }
            else
            {
                NewNode = Children[ChildIndex];
            }
            
            if (NewNode != ActiveChild)
            {
                ActiveChild?.OnEndNodeProcess();
                NewNode?.OnBeginNodeProcess(Context);
                ActiveChild = NewNode;
            }

            ActiveChildIndex = ChildIndex;
        }

        public void ResetNode()
        {
            OnEndNodeProcess();
            OnBeginNodeProcess(Context);
        }
    }
}