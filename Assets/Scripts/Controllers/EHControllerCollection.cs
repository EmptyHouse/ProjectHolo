using EmptyHouseGames.ProjectHolo.Network;
using EmptyHouseGames.ProjectHolo.Replay;
using UnityEngine;

namespace EmptyHouseGames.ProjectHolo.Controllers
{
    [CreateAssetMenu(fileName = "ControllerCollection", menuName = "ScriptableObjects/ControllerCollection", order = 1)]
    public class EHControllerCollection : ScriptableObject
    {
        [System.Serializable]
        private struct FAIController
        {
            public string CharacterId;
            public EHAIController2_0 Controller;
        }
        public EHPlayerController PlayerController;
        public EHPlayerControllerTraining PlayerControllerTraining;
        public EHTrainingController TrainingController;
        public EHUIController UIController;
        public EHBaseController DefaultController;
        public EHNetworkedController NetworkedController;
        public EHReplayController ReplayController;
        [SerializeField]
        private FAIController[] AIControllers;
        [SerializeField]
        private EHAIController2_0 DefaultAIController;
        public EHAIController OldAIController;

        public EHAIController2_0 GetAIControllerByCharacterID(string CharacterId)
        {
            foreach (FAIController AIControlData in AIControllers)
            {
                if (AIControlData.CharacterId == CharacterId)
                {
                    return AIControlData.Controller;
                }
            }

            return DefaultAIController;
        }
    }
}