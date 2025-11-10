using EmptyHouseGames.ProjectHolo.UI.Shared;
using UnityEngine;

namespace EmptyHouseGames.ProjectHolo.UI.Lobby
{
    public class EHLobbyButton : MonoBehaviour
    {
        private readonly int Anim_Selected = Animator.StringToHash("Selected");
    
        private Animator AssociatedAnimator;
        private EHButton AssociatedButton;
    
        private void Awake()
        {
            AssociatedAnimator = GetComponent<Animator>();
            AssociatedButton = GetComponent<EHButton>();
            AssociatedAnimator.SetBool(Anim_Selected, AssociatedButton.IsSelected);
            AssociatedButton.OnButtonSelected.AddListener(OnButtonSelected);
            AssociatedButton.OnButtonDeselected.AddListener(OnButtonDeselected);
        }

        private void OnButtonSelected()
        {
            AssociatedAnimator.SetBool(Anim_Selected, true);
        }

        private void OnButtonDeselected()
        {
            AssociatedAnimator.SetBool(Anim_Selected, false);
        }
    }
}
