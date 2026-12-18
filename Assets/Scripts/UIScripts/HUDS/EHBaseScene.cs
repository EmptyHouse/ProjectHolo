using System.Collections.Generic;
using UnityEngine;

using EmptyHouseGames.ProjectHolo.Managers;

namespace EmptyHouseGames.ProjectHolo.UI.HUD
{
    public class EHBaseScene : MonoBehaviour
    {
        [SerializeField] private AnimationClip OnShowAnimation;
        [SerializeField]
        [Tooltip("Mark this true if this is a scene that will act as a popup instead of an entirely different window")]
        private bool isPopupScene = false;
        [SerializeField]
        private bool shouldNotStack = false;

        protected EHBaseHUD AssociatedHUD;
        [SerializeField]
        protected List<EHSelectableUI> SelectableUIList;
        protected int CurrentSelectableIndex = -1;
        public bool IsPopupScene { get { return isPopupScene; } }
        private FVector2Int PreviousInput = FVector2Int.Zero;
        protected Animator Anim;

        #region monobehaviour methods
        protected virtual void Awake()
        {
            AssociatedHUD = GetComponentInParent<EHBaseHUD>();
            if (!AssociatedHUD)
            {
                AssociatedHUD = EHGameInstance.Instance.GameHUD;
            }

            Anim = GetComponent<Animator>();
        }

        protected virtual void Start()
        {
            //DeselectAllElements();
        }

        #endregion monobehaviour methods

        public void SetAssociatedHUD(EHBaseHUD AssociatedHUD)
        {
            this.AssociatedHUD = AssociatedHUD;
        }

        #region scene methods
        public virtual void OnShowScene()
        {
            DeselectAllElements();
            this.gameObject.SetActive(true);
            if (CurrentSelectableIndex < 0 && SelectableUIList.Count > 0)
            {
                CurrentSelectableIndex = 0;
            }
            SelectUIElement(CurrentSelectableIndex, true);
            if (OnShowAnimation) Anim.Play(OnShowAnimation.name);
        }

        public virtual void OnHideScene()
        {
            this.gameObject.SetActive(false);
            PreviousInput = FVector2Int.Zero;
        }

        public virtual void PushMe()
        {
            AssociatedHUD.PushScene(this);
            SelectUIElement(0);
        }

        public virtual void PopMe()
        {
            AssociatedHUD.PopScene(this);
            CurrentSelectableIndex = -1;
        }

        protected bool IsOnStack()
        {
            return AssociatedHUD.IsSceneInStack(this);
        }
        #endregion scene methods
        protected virtual void SelectUIElement(int SelectableIndex, bool ForceSelect = false)
        {
            if (SelectableUIList.Count == 0) return;
            int AdjustedIndex = (SelectableIndex + SelectableUIList.Count) % SelectableUIList.Count;
            if (AdjustedIndex != CurrentSelectableIndex || ForceSelect)
            {
                if (CurrentSelectableIndex >= 0)
                {
                    SelectableUIList[CurrentSelectableIndex].OnDeselected();
                }
                CurrentSelectableIndex = AdjustedIndex;
                SelectableUIList[CurrentSelectableIndex].OnSelected();
                if (!ForceSelect) AssociatedHUD.PlayAudio(EHBaseHUD.EAudioType.Select);
            }
        }

        protected void DeselectAllElements()
        {
            foreach (EHSelectableUI SelectableUI in SelectableUIList)
            {
                SelectableUI.OnDeselected();
            }
        }

        public virtual void OnSubmitButtonPressed(bool IsDown, int Index)
        {
            if (IsDown && CurrentSelectableIndex >= 0)
            {
                SelectableUIList[CurrentSelectableIndex].OnPressed();
            }
        }
    
        public virtual void OnBackButtonPressed(bool IsDown, int Index) { }

        public virtual void OnConfirmButtonPressed(bool IsDown, int Index) { }

        public virtual void OnRebindButtonPressed(bool IsDown, int Index) { }
    
        public virtual void OnCreditsButtonPressed(bool isDown, int Index) { } 

        // The west face button, or R or Tab on a keyboard
        public virtual void OnResetDefaultsButtonPressed(bool IsDown, int Index) { }

        public virtual void OnDirectionalInput(FVector2Int InputDirection, int Index)
        {
            SelectUIElement(CurrentSelectableIndex + InputDirection.Y);
            EHSelectableUI CurrentSelectedUI = GetCurrentlySelectedUI();
            if (CurrentSelectedUI && CurrentSelectedUI.GetIsDisabled())
            {
                OnDirectionalInput(InputDirection, Index);
                return;
            }
            if (CurrentSelectedUI != null)
            {
                CurrentSelectedUI.OnHorizontalDirectionChanged(InputDirection.X);
            }

            PreviousInput = InputDirection;
        }

    

        public EHSelectableUI GetCurrentlySelectedUI()
        {
            if (CurrentSelectableIndex < 0 || CurrentSelectableIndex >= SelectableUIList.Count) return null;

            return SelectableUIList[CurrentSelectableIndex];
        }
    }
}