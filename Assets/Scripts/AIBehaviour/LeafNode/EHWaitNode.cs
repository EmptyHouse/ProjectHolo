namespace ProjectHolo.AIBehaviour.LeafNode
{
    public class EHWaitNode : EHLeafNode
    {
        private int GameFrameEndTime;

        public override void OnBeginNodeProcess(EHBlackboard Context)
        {
            base.OnBeginNodeProcess(Context);
        }

        public override ENodeStatus ProcessNode()
        {
            int CurrentFrame = EHGameInstance.Instance.GameState.CurrentFrame;
            if (CurrentFrame < GameFrameEndTime) return ENodeStatus.Running;
            return ENodeStatus.Success;
        }
    }
}