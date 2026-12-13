namespace ProjectHolo.AIBehaviour.DecoratorNode
{
    /// <summary>A node with exactly one child that changes how or when the child runs.</summary>
    public abstract class EHDecoratorNode : EHAINode
    {
        protected EHAINode Child => Children[0];

        protected EHDecoratorNode(string Name, EHAINode Child) : base(Name)
        {
            AddChild(Child);
        }
    }
}
