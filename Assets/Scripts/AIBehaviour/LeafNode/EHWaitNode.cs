using EmptyHouseGames.ProjectHolo.Managers;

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
            int CurrentFrame = EHGameInstance.Instance.GameState.r_CurrentFrame;
            if (CurrentFrame < GameFrameEndTime) return ENodeStatus.Running;
            return ENodeStatus.Success;
        }
    }
}