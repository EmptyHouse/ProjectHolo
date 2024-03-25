using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace EmptyHouseGames.AIBehaviour
{
    public enum ENodeState
    {
        Running,
        Success,
        Failure,
    }
    
    public class EHAIBehaviourNode
    {
        protected ENodeState State;
        public EHAIBehaviourNode Parent;
        protected List<EHAIBehaviourNode> Children = new List<EHAIBehaviourNode>();
        private Dictionary<int, object> NodeData = new Dictionary<int, object>();

        public EHAIBehaviourNode()
        {
            Parent = null;
        }

        public EHAIBehaviourNode(List<EHAIBehaviourNode> Nodes)
        {
            foreach (EHAIBehaviourNode Node in Nodes)
            {
                AddChildNode(Node);
            }
        }

        public void AddChildNode(EHAIBehaviourNode Node)
        {
            Node.Parent = this;
            Children.Add(Node);
        }

        public virtual ENodeState Evaluate()
        {
            return ENodeState.Failure;
        }

        public void SetData(int Key, object Value)
        {
            NodeData[Key] = Value;
        }

        public object GetData(int Key)
        {
            if (NodeData.TryGetValue(Key, out object Value))
            {
                return Value;
            }

            if (Parent == null) return null;
            
            return Parent.GetData(Key);
        }

        public bool RemoveData(int Key)
        {
            if (NodeData.ContainsKey(Key))
            {
                NodeData.Remove(Key);
                return true;
            }

            if (Parent == null) return false;
            return Parent.RemoveData(Key);
        }
    }
}

