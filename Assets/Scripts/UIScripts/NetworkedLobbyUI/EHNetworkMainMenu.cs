using System.Collections;
using EmptyHouseGames.ProjectHolo.Managers;
using EmptyHouseGames.ProjectHolo.Network;
using EmptyHouseGames.ProjectHolo.UI.HUD;
using UnityEngine;

namespace EmptyHouseGames.ProjectHolo.UI.Networked
{
    public class EHNetworkMainMenu : EHBaseScene
    {
        private enum ENetworkState
        {
        
        }
    
        [SerializeField] private SceneField LobbyScene;
    
        protected override void Awake()
        {
            base.Awake();
            AssociatedHUD.GetComponent<Canvas>().worldCamera = UnityEngine.Camera.main;
        }

        protected override void Start()
        {
            base.Start();
            if (Application.platform == RuntimePlatform.WebGLPlayer)
            {
                StartCoroutine(ShowWebGLMessage());
                return;
            }
            BeginLoginAuthentication();
        }

        private IEnumerator ShowWebGLMessage()
        {
            EHNetworkMessage MessageScene = (EHNetworkMessage)AssociatedHUD.FindSceneByName("Notice");
            MessageScene.ShowMessage("Please Download the Game To Access Online Features!");
            yield return new WaitForSecondsRealtime(3.5f);
            OnReturnToLobbyButtonPressed();
        }

        private async void BeginLoginAuthentication()
        {
            if (EHAuthenticationService.IsSignedIn())
            {
                return;
            }

            EHNetworkMessage MessageScene = (EHNetworkMessage)AssociatedHUD.FindSceneByName("Notice");
            MessageScene.ShowMessage("Mul_SnIn");
            await EHAuthenticationService.Login();
            AssociatedHUD.PopScene(MessageScene);
        }

        private void Logout()
        {
            EHAuthenticationService.Logout();
        }

        public override void OnRebindButtonPressed(bool IsDown, int Index)
        {
            base.OnRebindButtonPressed(IsDown, Index);
            if (IsDown)
            {
                AssociatedHUD.PushScene("ControllerBind");
            }
        }
    
        public void OnReturnToLobbyButtonPressed()
        {
            ReturnToLobbyScreen();
        }

        public void OnQuickMatchButtonPressed()
        {
            CreateOrJoinAMatch();
        }

        private void CreateOrJoinAMatch()
        {
            EHNetworkMessage MessageScene = (EHNetworkMessage)AssociatedHUD.FindSceneByName("Notice");
            MessageScene.ShowMessage("Mul_Src");
            EHNetworkManager.Instance.CreateOrJoinLobby();
        }

        public void OnChangeCharacterButtonPressed()
        {
            OpenCharacterSelectScreen();
        }

        public override void OnBackButtonPressed(bool IsDown, int Index)
        {
            base.OnBackButtonPressed(IsDown, Index);
            if (IsDown)
            {
                ReturnToLobbyScreen();
            }
        }

        private void ReturnToLobbyScreen()
        {
            Logout();
            EHGameInstance.Instance.LoadLevel(LobbyScene);
        }

        private void OpenCharacterSelectScreen()
        {
            AssociatedHUD.PushScene("CharacterSelect");
        }
    }
}