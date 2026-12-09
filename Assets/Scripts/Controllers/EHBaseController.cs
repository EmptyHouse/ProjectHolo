using UnityEngine.Events;
using UnityEngine;

using EmptyHouseGames.ProjectHolo.Characters;
using EmptyHouseGames.ProjectHolo.Managers;
using EmptyHouseGames.ProjectHolo.PlayerState;

namespace EmptyHouseGames.ProjectHolo.Controllers
{
    public class EHBaseController : MonoBehaviour, ITickable
    {
        [System.Flags]
        public enum EButtonInput : byte
        {
            None = 0x00,
            Up = 0x01,
            Down = 0x02,
            Left = 0x04,
            Right = 0x08,
            Light = 0x10,
            Medium = 0x20,
            Heavy = 0x40,
            Special = 0x80,
            DirectionButtons = 0x0f,
            FaceButtons = 0xf0,
            All = 0xff,
        }

        #region const values
        protected const int InputHistorySize = 10000;
        #endregion const values

        #region members
        public const int OnlineInputButtonDelay = 5;
        public const int DefaultInputButtonDelay = 3;
        // The number of frames between an input occuring and the event taking place. This will be used as local lag in game, but to help with networking as well
        public static int InputButtonDelay = 3;
        // The character that our controller will possess
        public EHPlayableCharacter PossessedCharacter { get; set; }
        public EHPlayerState PlayerState { get; set; }
        /// <summary>
        /// True for controllers whose inputs are produced by the game itself (training dummy, AI) rather than read from
        /// a device. Their TickInput is part of the simulation and runs again when frames are replayed after a
        /// rollback, so it must only depend on state the controller saves.
        /// </summary>
        public virtual bool IsSimulationDriven => false;
        // The input history throughout one round
        protected EButtonInput[] InputHistory = new EButtonInput[InputHistorySize];
        protected int CurrentFrame => EHGameInstance.Instance.GameState.r_CurrentFrame;
        public EButtonInput CurrentInput => InputHistory[EHMath.Mod(CurrentFrame, InputHistorySize)];
        public EButtonInput PreviousInput => InputHistory[EHMath.Mod(CurrentFrame - 1, InputHistorySize)];
        public byte PlayerNum { get; set; }
        #endregion members

        #region events
        // Event triggered whenever a button down event occurs
        public UnityAction<EButtonInput> OnButtonPressedEvent;
        // Event triggered whenever a button released event occurs
        public UnityAction<EButtonInput> OnButtonReleasedEvent;
        #endregion events

        #region override methods

        protected virtual void Awake()
        {
            
        }

        public virtual void Tick()
        {
            UpdateControllerState();
        }

        MonoBehaviour ITickable.BaseBehaviour => this;
        #endregion override methods
        /// <summary>
        /// Call this method when we want to update the input array with the current input at this frame.
        /// NOTE: do not call this method when perfroming rollback
        /// </summary>
        public virtual void TickInput()
        {
            AssignTrueButtonInputAtFrame(CurrentFrame, GetCurrentInputState());
        }

        public virtual void OnCharacterWasPossessed()
        {
            
        }

        protected void UpdateControllerState()
        {
            // Process our button events
            EButtonInput ButtonEvents = CurrentInput ^ PreviousInput;
            if (ButtonEvents != 0)
            {
                if ((ButtonEvents & CurrentInput) != 0)
                {
                    OnButtonPressedEvent?.Invoke(ButtonEvents & CurrentInput);
                }
                if ((ButtonEvents & ~CurrentInput) != 0)
                {
                    OnButtonReleasedEvent?.Invoke(ButtonEvents & ~CurrentInput);
                }
            }
        }

        public EButtonInput GetButtonInputAtFrame(int GameFrame)
        {
            return InputHistory[EHMath.Mod(GameFrame, InputHistorySize)];
        }

        public void AssignButtonInputAtFrame(int GameFrame, EButtonInput ButtonInput)
        {
            InputHistory[EHMath.Mod(GameFrame, InputHistory.Length)] = ButtonInput;
        }

        protected virtual EButtonInput GetCurrentInputState()
        {
            return GetTrueButtonInputAtFrame(CurrentFrame);// else we will assign the previous input as the game frame
        }

        // Returns the button input state at the frame entered without a frame delay
        public EButtonInput GetTrueButtonInputAtFrame(int GameFrame)
        {
            return InputHistory[GameFrame + InputButtonDelay];
        }
        
        // 
        public void AssignTrueButtonInputAtFrame(int GameFrame, EButtonInput ButtonInput)
        {
            InputHistory[EHMath.Mod(GameFrame + InputButtonDelay, InputHistory.Length)] = ButtonInput;
        }
        #region getter methods
        // Returns true if the button is currently being held
        public bool GetButtonHeld(EButtonInput ButtonInput)
        {
            return (CurrentInput & ButtonInput) != 0;
        }

        public int GetHorizontalAxis()
        {
            return (GetButtonHeld(EButtonInput.Left) ? -1 : 0) + (GetButtonHeld(EButtonInput.Right) ? 1 : 0);
        }

        public int GetVerticalAxis()
        {
            if (GetButtonHeld(EButtonInput.Up)) return 1;
            return GetButtonHeld(EButtonInput.Down) ? -1 : 0;
        }
        #endregion getter methods
        // This should only be accessed by the network GameMode/Manager. Otherwise the inputs will be updated every frame as normal
        public void RewriteInputHistory(ushort EndFrame, byte[] Inputs)
        {
            for (int i = 0; i < Inputs.Length; ++i)
            {
                InputHistory[EndFrame - i] = (EButtonInput)Inputs[i];
            }
        }

        public void ResetController()
        {
            InputHistory = new EButtonInput[InputHistorySize];// this should be saved in the future when we change rounds...
        }

        public EHBaseController GetOpponentController()
        {
            return EHGameInstance.Instance.GameState.GetOpponentController(this);
        }

        public bool WasInputPressedWithinFrames(EButtonInput ButtonInput, int FramesAhead)
        {
            EButtonInput Input = GetButtonInputAtFrame(CurrentFrame-1);
            if ((Input & ButtonInput) != 0) return false;
            
            for (int i = 0; i < FramesAhead; ++i)
            {
                Input = GetButtonInputAtFrame(CurrentFrame - i);
                if ((Input & ButtonInput) != 0) return true;
            }
            
            return false;
        }

        public void DebugPrintInputs()
        {
            string DebugString = "";
            for (int i = 0; i < CurrentFrame; ++i)
            {
                DebugString += $"Frame {i} Input {(int)InputHistory[i]}\n";
            }
            Debug.Log(DebugString);
        }
        
        public bool VerifyControllerInput(int StartFrame, byte[] Inputs, out int ConflictFrame)
        {
            ConflictFrame = -1;
            for (int i = 0; i < Inputs.Length; ++i)
            {
                if ((EButtonInput)Inputs[i] != GetTrueButtonInputAtFrame(StartFrame + i))
                {
                    ConflictFrame = StartFrame + i;
                    return false;
                }
            }

            return true;
        }
    }
    [System.Serializable]
    public struct FButtonNetworkData
    {
        public ushort Input;
        public ushort Frame;
    }
}

