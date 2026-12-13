using EmptyHouseGames.ProjectHolo.UI.HUD;
using EmptyHouseGames.ProjectHolo.UI.Shared;
using UnityEngine;

namespace EmptyHouseGames.ProjectHolo.UI.Networked
{
    public class EHNetworkControllerBind : EHBaseScene
    {
        [SerializeField] private EHUIControllerBindingScreen ControllerBindingScreen;
    
        protected override void Awake()
        {
            base.Awake();
            ControllerBindingScreen.OnRebindScreenClosed += OnRebindScreenClosed;
        }

        private void OnRebindScreenClosed(int PlayerIndex)
        {
            PopMe();
        }

        public override void OnShowScene()
        {
            base.OnShowScene();
            ControllerBindingScreen.OpenControllerRebindingScreen(AssociatedHUD.UIPlayerController);
        }
    }
}

