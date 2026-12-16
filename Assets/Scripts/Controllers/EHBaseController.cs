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
        // Enough for about 18 minutes, which is 10 rounds that run out the clock (a match is 3 at most) and the same
        // limit online matches have. Training can go on longer than that, and then overwrites its oldest inputs
        protected const int InputHistorySize = 65536;
        #endregion const values

        #region members
        public const int OnlineInputButtonDelay = 3;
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
        /// <summary>
        /// False for controllers that only start playing once the countdown of a round is over (CPUs)
        /// </summary>
        public virtual bool TakesInputDuringCountdown() => true;
        // The inputs of the whole match, by EHGameState.r_CurrentFrame. Every round continues where the last one ended
        protected EButtonInput[] InputHistory = new EButtonInput[InputHistorySize];
        protected int CurrentFrame => EHGameInstance.Instance.GameState.r_CurrentFrame;
        // Nothing between rounds. The input delay can leave inputs waiting when a round ends, and the frame stands still
        // until the next round, so they would be pressed over and over
        public EButtonInput CurrentInput => EHGameInstance.Instance.GameState.IsRoundRunning()
            ? InputHistory[EHMath.Mod(CurrentFrame, InputHistorySize)] : EButtonInput.None;
        // Nothing on the first frame of a round, so buttons held when the last round ended are not released in this one
        public EButtonInput PreviousInput => CurrentFrame <= EHGameInstance.Instance.GameState.r_RoundStartFrame
            ? EButtonInput.None : InputHistory[EHMath.Mod(CurrentFrame - 1, InputHistorySize)];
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
            return InputHistory[EHMath.Mod(GameFrame + InputButtonDelay, InputHistory.Length)];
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
                DebugString += $"Frame {i} Input {(int)GetButtonInputAtFrame(i)}\n";
            }
            Debug.Log(DebugString);
        }
    }
    [System.Serializable]
    public struct FButtonNetworkData
    {
        public ushort Input;
        public ushort Frame;
    }
}

