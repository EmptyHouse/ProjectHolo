using EmptyHouseGames.ProjectHolo;
using UnityEngine;


namespace EmptyHouseGames.ProjectHolo.UI.Shared
{
    public class EHButtonLobby : EHButton
    {
        private enum EDirection
        {
            North,
            South,
            East,
            West,
        }
    
        private readonly int Anim_Selected = Animator.StringToHash("Selected");
        private Animator Anim;
        [SerializeField] private DirectionalNode[] ConnectedButtons;

        protected void Awake()
        {
            Anim = GetComponent<Animator>();
        }

        protected void OnEnable()
        {
            Anim.SetBool(Anim_Selected, IsSelected);
        }

        public override void OnSelected()
        {
            base.OnSelected();
            Anim.SetBool(Anim_Selected, true);
        }

        public override void SetDisabled(bool IsDisabled)
        {
            base.SetDisabled(IsDisabled);
            Color ButtonColor = IsDisabled ? new Color(0.35f,0.35f,0.35f,1) : Color.white;
       
            if (UI_ButtonImage) UI_ButtonImage.color = ButtonColor;

            if (UI_ButtonText)
            {
                UI_ButtonText.SetTextColor(ButtonColor);
            }
        }

        public override void OnDeselected()
        {
            base.OnDeselected();
            Anim.SetBool(Anim_Selected, false);
        }

        public EHSelectableUI GetSelectableUIInDirection(FVector2Int Direction)
        {
            int XDirection = Direction.X;
            int YDirection = Direction.Y;
            EHSelectableUI ConnectedUI = null;
            if (YDirection != 0)
            {
                ConnectedUI = YDirection < 0 ? GetUIInDirection(EDirection.North) : GetUIInDirection(EDirection.South);
                if (ConnectedUI != null && !ConnectedUI.GetIsDisabled()) return ConnectedUI;
            }

            if (XDirection != 0)
            {
                ConnectedUI = XDirection > 0 ? GetUIInDirection(EDirection.East) : GetUIInDirection(EDirection.West);
                if (ConnectedUI != null && !ConnectedUI.GetIsDisabled())
                {
                    return ConnectedUI;
                }
            }
        
            return null;
        }

        private EHSelectableUI GetUIInDirection(EDirection Direction)
        {
            foreach (DirectionalNode Node in ConnectedButtons)
            {
                if (Node.Direction == Direction)
                {
                    return Node.SelectableUI;
                }
            }

            return null;
        }

        [System.Serializable]
        private class DirectionalNode
        {
            public EDirection Direction;
            public EHSelectableUI SelectableUI;
        }
    }
}