using UnityEngine;

namespace ProjectHolo.AIBehaviour.LeafNode
{
    public abstract class EHLeafNode : EHAINode
    {
        public override void AddChild(EHAINode Node)
        {
            Debug.LogError("[AI] Leaf Nodes Should NOT contain any children");
        }
    }
}