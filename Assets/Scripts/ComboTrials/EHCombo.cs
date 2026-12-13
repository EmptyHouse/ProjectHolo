using EmptyHouseGames.ProjectHolo.Animation;
using EmptyHouseGames.ProjectHolo.Controllers;
using UnityEngine;

namespace EmptyHouseGames.ProjectHolo.ComboTrials
{
    public enum EComboMoveType
    {
        Attack,     // This type of move just needs to listen for the action state to play
        Hit,        // This type of move requires a hitconfirm
        Projectile, //
    }
    [System.Serializable]
    public struct FComboMove
    {
        public EHState Attack;
        public int NumberOfAttacks;
        public bool DoesNotRequireHitConfirm;
        public EComboMoveType MoveType;
    }
    
    [CreateAssetMenu(fileName = "Combo", menuName = "ComboMode/Combo", order = 1)]
    public class EHCombo : ScriptableObject
    {
        [SerializeField] private string OpponentId;
        [SerializeField] private string StageId;
        [SerializeField] private string ComboName;
        [SerializeField] private FComboMove[] ComboMoves;
        [SerializeField] private EHBaseController.EButtonInput[] DemoButtonInputs;
        public bool IsComplete { get; private set; }

        public void SaveDemoInputs(EHBaseController.EButtonInput[] Inputs)
        {
            int StartIndex = GetStartIndex(Inputs);
            int EndIndex = GetEndIndex(Inputs);
            if (StartIndex < 0 || EndIndex < 0)
            {
                Debug.LogWarning("Invalid Input to save...");
            }

            DemoButtonInputs = Inputs;
            // Trim Empty Buttons

        }

        private int GetStartIndex(EHBaseController.EButtonInput[] Inputs)
        {
            for (int i = 0; i < Inputs.Length; ++i)
            {
                if (Inputs[i] != EHBaseController.EButtonInput.None) return i;
            }

            return -1;
        }

        private int GetEndIndex(EHBaseController.EButtonInput[] Inputs)
        {
            for (int i = Inputs.Length - 1; i >= 0; --i)
            {
                if (Inputs[i] != EHBaseController.EButtonInput.None) return i;
            }

            return -1;
        }

        public void SetIsComboComplete()
        {
            IsComplete = true;
        }
    }
}