namespace ProjectHolo.AIBehaviour.LeafNode
{
    /// <summary>A node with no children: a condition check or an action that writes inputs.</summary>
    public abstract class EHLeafNode : EHAINode
    {
        protected EHLeafNode(string Name) : base(Name) { }
    }
}
