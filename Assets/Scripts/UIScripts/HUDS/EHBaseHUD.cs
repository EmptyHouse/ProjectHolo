using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine.Events;
using UnityEngine;
using UnityEngine.InputSystem;
using static UnityEngine.InputSystem.InputAction;

using EmptyHouseGames.ProjectHolo;
using EmptyHouseGames.ProjectHolo.Audio;
using EmptyHouseGames.ProjectHolo.Managers;
using UnityEngine.UI;

namespace EmptyHouseGames.ProjectHolo.UI.HUD
{
    public class EHBaseHUD : MonoBehaviour
    {
    
        #region const values
        private const float JoystickThreshold = .5f;
        private const float WaitTimeBeforeAutoScroll = .35f;
        private const float WaitTimeAutoScroll = .1f;

    

        protected const string AudioSelect = "Select";
        protected const string AudioSubmit = "Submit";
        protected const string AudioCancel = "Cancel";
        protected const string AudioScrollTick = "Scroll";
        protected const string AudioCursorMove = "Move";
        protected const string AudioError = "Error";
        #endregion const values

        public UnityAction OnSubmitButtonDel;
        public UnityAction OnCanceledButtonDel;
        public UnityAction OnConfirmButtonDel;
        public UnityAction<FVector2Int, int> OnDirectionalInputDel;

        // Controller variables
        public EHUIController UIPlayerController;

        private InputAction MoveAction;
        private InputAction SubmitAction;
        private InputAction CancelAction;

        private FVector2Int CurrentDirectionalInput;

        public EHBaseScene InitialScene;
        // Scene our HUD UI is going to have to tick at the very end of a frame, we will instead have the HUD keep track of all tickable components
        private List<ITickable> TickableUIComponents = new List<ITickable>();
        private Stack<EHBaseScene> SceneStack = new Stack<EHBaseScene>();
        [SerializeField]
        private List<FSceneTableRow> ScenesTable = new List<FSceneTableRow>();
        protected EHAudioComponent AudioComponent;

        public EHBaseScene ActiveScene
        {
            get
            {
                if (SceneStack.TryPeek(out EHBaseScene outScene))
                {
                    return outScene;
                }

                return null;
            }
        }
    

        #region monobehaviour methods
        protected virtual void Awake()
        {
            foreach (MonoBehaviour Child in GetComponentsInChildren<MonoBehaviour>(true))
            {
                if (Child is ITickable && Child != this)
                { 
                    TickableUIComponents.Add((ITickable)Child);
                }
            }
            foreach (FSceneTableRow Row in ScenesTable)
            {
                Row.Scene.SetAssociatedHUD(this);
            }
            UIPlayerController.OnButtonPressedEvent += OnUIButtonPressed;
            UIPlayerController.OnDirectionalEvent += OnDirectionalInput;
            AudioComponent = GetComponent<EHAudioComponent>();
            float Scale = 16f / 9f;
            float ScreenRatio = (float)Screen.width / Screen.height;
            if (ScreenRatio > Scale)
            {
                GetComponent<CanvasScaler>().matchWidthOrHeight = 1;
            }
        }

        protected virtual void OnDestroy()
        {
            UninitializeAllPlayerDevices();
        }

        private void OnUIButtonPressed(EHUIController.EUIButtonInput ButtonInput, int Index)
        {
            switch (ButtonInput)
            {
                case EHUIController.EUIButtonInput.Submit:
                    OnSubmitButtonDel?.Invoke();
                    ActiveScene?.OnSubmitButtonPressed(true, Index);
                    break;
                case EHUIController.EUIButtonInput.Cancel:
                    OnCanceledButtonDel?.Invoke();
                    ActiveScene?.OnBackButtonPressed(true, Index);
                    break;
                case EHUIController.EUIButtonInput.Confirm:
                    OnConfirmButtonDel?.Invoke();
                    ActiveScene?.OnConfirmButtonPressed(true, Index);
                    break;
                case EHUIController.EUIButtonInput.Rebind:
                    ActiveScene?.OnRebindButtonPressed(true, Index);
                    break;
                case EHUIController.EUIButtonInput.Credits:
                    ActiveScene?.OnCreditsButtonPressed(true, Index);
                    break;
                case EHUIController.EUIButtonInput.ResetDefaults:
                    ActiveScene?.OnResetDefaultsButtonPressed(true, Index);
                    break;
            }
        }

        private void OnDirectionalInput(FVector2Int InputDirection, int Index)
        {
            if (InputDirection != FVector2Int.Zero)
            {
                InputDirection.Y = -InputDirection.Y;
                OnDirectionalInputDel?.Invoke(InputDirection, Index);
                ActiveScene?.OnDirectionalInput(InputDirection, Index);
            }
        }

        private void OnUIButtonReleased(EHUIController.EUIButtonInput ButtonInput, int Index)
        {
            switch (ButtonInput)
            {
                case EHUIController.EUIButtonInput.Submit:

                    break;
                case EHUIController.EUIButtonInput.Cancel:

                    break;
            }
        }

   

        public virtual void TickHUD()
        {
            foreach (ITickable TickableChild in TickableUIComponents)
            {
                if (TickableChild.BaseBehaviour.gameObject.activeInHierarchy)
                {
                    TickableChild.Tick();
                }
            }
        }
        #endregion monobehaviour methods

        public virtual void InitializeGameHUD(EHMatchConfig GameConfig)
        {
            InitializePlayerDevices(EHGameInstance.GetAllValidDevices());
            if (!InitialScene) return;
            PushScene(InitialScene);
        }
        #region scene methods
        // Adds a scene to the stack
        public void PushScene(EHBaseScene Scene)
        {
            EHBaseScene PreviousScene = SceneStack.Count > 0 ? SceneStack.Peek() : null;
            if (PreviousScene != null && !Scene.IsPopupScene)
            {
                PreviousScene.OnHideScene();
            }
            Scene.OnShowScene();
            SceneStack.Push(Scene);
        }

        // Removes a scene from the stack
        public void PopScene(EHBaseScene Scene)
        {
            if (SceneStack.Contains(Scene))
            {
                Scene.gameObject.SetActive(false);
                Scene.OnHideScene();
                SceneStack.Pop();
                if (SceneStack.TryPeek(out EHBaseScene outScene))
                {
                    outScene.OnShowScene();
                }
            }
        }

        public void PushScene(string SceneName)
        {
            EHBaseScene Scene = FindSceneByName(SceneName);
            if (Scene == null)
            {
                Debug.LogWarning("Scene Name " + SceneName + " Could Not Be Found");
                return;
            }
            PushScene(Scene);
        }

        public void PopScene(string SceneName)
        {
            EHBaseScene Scene = FindSceneByName(SceneName);
            if (Scene == null)
            {
                Debug.LogWarning("Scene Name " + SceneName + " Could Not Be Found");
                return;
            }
            PopScene(Scene);
        }

        public EHBaseScene FindSceneByName(string SceneName)
        {
            foreach (FSceneTableRow Row in ScenesTable)
            {
                if (Row.Id == SceneName)
                {
                    return Row.Scene;
                }
            }
            return null;
        }

        // Returns whether or not our scene is currently in our HUD Scene Stack
        public bool IsSceneInStack(EHBaseScene Scene)
        {
            return SceneStack.Contains(Scene);
        }

        public bool IsSceneInStack(string SceneName)
        {
            EHBaseScene Scene = FindSceneByName(SceneName);
            return IsSceneInStack(Scene);
        }
        #endregion scene methods

        public virtual void InitializePlayerDevices(InputDevice[] PlayerDevices)
        {
            if (UIPlayerController == null) return;
            UIPlayerController.InitializePlayerInput(PlayerDevices);
        }

        public virtual void UninitializeAllPlayerDevices()
        {
            if (UIPlayerController == null) return;
            UIPlayerController.UninitializePlayerInput();
        }


        private Vector2Int GetAdjustedPlayerInput(Vector2 RawInput)
        {
            int X = Mathf.Abs(RawInput.x) > JoystickThreshold ? 1 : 0;
            int Y = Mathf.Abs(RawInput.y) > JoystickThreshold ? 1 : 0;
            return new Vector2Int(X * (int)Mathf.Sign(RawInput.x), -Y * (int)Mathf.Sign(RawInput.y));
        }
    
        #region audio

        public enum EAudioType
        {
            Select,
            Submit,
            Cancel,
            Scroll,
            Move,
            Error,
        }

        public virtual void PlayAudio(EAudioType Type)
        {
            if (AudioComponent == null)
            {
                Debug.LogWarning("No Audio Component has been set up for this HUD: " + name);
                return;
            }
            switch (Type)
            {
                case EAudioType.Submit:
                    AudioComponent.PlaySoundFX(AudioSubmit);
                    break;
                case EAudioType.Select:
                    AudioComponent.PlaySoundFX(AudioSelect);
                    break;
                case EAudioType.Cancel:
                    AudioComponent.PlaySoundFX(AudioCancel);
                    break;
                case EAudioType.Scroll:
                    AudioComponent.PlaySoundFX(AudioScrollTick);
                    break;
                case EAudioType.Move:
                    AudioComponent.PlaySoundFX(AudioCursorMove);
                    break;
                case EAudioType.Error:
                    AudioComponent.PlaySoundFX(AudioError);
                    break;
            }
        }

        public void PlayAudio(string AudioId)
        {
            if (AudioComponent == null)
            {
                Debug.LogWarning("No Audio Component Has been set up for this HUD: " + name);
                return;
            }
        
            AudioComponent.PlaySoundFX(AudioId);
        }
        #endregion audio
    }

    [System.Serializable]
    public struct FSceneTableRow
    {
        public string Id;
        public EHBaseScene Scene;
    }
}