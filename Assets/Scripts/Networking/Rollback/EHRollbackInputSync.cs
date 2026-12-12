using System;

namespace EmptyHouseGames.ProjectHolo.Network
{
    /// <summary>
    /// One network message of player inputs. Holds every input the other player has not confirmed yet, so a lost packet
    /// is covered by the next one.
    /// </summary>
    public struct FInputPacket
    {
        // Match input number of Inputs[0]
        public ushort FirstInput;
        // The next input the sender needs from us. Everything before it has arrived
        public ushort NextExpectedInput;
        // How many inputs the sender has produced past the last one it got from us. Used to keep the two games in step
        public sbyte Advantage;
        public byte[] Inputs;
    }

    /// <summary>
    /// Keeps track of both players' inputs in an online match, and guesses the other player's until they arrive.
    ///
    /// Two kinds of numbers are used here:
    ///  - Round frame: EHGameState.r_CurrentFrame. Restarts at 0 every round.
    ///  - Match input number: counts inputs and never restarts, so a late packet can't be mistaken for another round's.
    /// An input made on round frame F has the number RoundOffset + F, and is used InputDelay frames later.
    ///
    /// This knows nothing about the game or Unity. EHNetworkedGameMode_DelayBased connects it to them.
    /// </summary>
    public class EHRollbackInputSync
    {
        // How many frames may be simulated on guessed inputs before we have to wait for the other player.
        // Must stay well below EHGameSerializationManager.MaxRollbackFrames
        public const int MaxPredictionFrames = 8;
        private const int MaxInputsPerPacket = 64;
        // About 18 minutes of fighting. The numbers must fit in a ushort
        private const int MaxInputs = ushort.MaxValue;
        private const int FramesPerTimeSync = 10;

        private readonly int InputDelay;
        private readonly byte[] LocalInputs = new byte[MaxInputs];
        private readonly byte[] RemoteInputs = new byte[MaxInputs];
        // The remote inputs the simulation really used. Differs from RemoteInputs where the guess was wrong
        private readonly byte[] UsedRemoteInputs = new byte[MaxInputs];

        // The match input number of round frame 0
        public int RoundOffset { get; private set; }
        public int LastLocalInput { get; private set; } = -1;
        public int LastRemoteInput { get; private set; } = -1;
        // The last of our inputs that we know the other player has
        public int LastAckedInput { get; private set; } = -1;

        private int RollbackFrame = -1;
        private int HoldFrame = -1;
        private int RemoteAdvantage;
        private int TimeSyncFrames;
        private int TimeSyncTotal;

        public EHRollbackInputSync(int InputDelay)
        {
            this.InputDelay = InputDelay;
        }

        #region local inputs
        /// <summary>
        /// True if we have not stored the local input made on this frame yet. Each frame's input may only be read once:
        /// it might already have been sent, and the two games would disagree if it changed.
        /// </summary>
        public bool NeedsLocalInput(int Frame) => LastLocalInput < RoundOffset + Frame;

        public void AddLocalInput(byte Input)
        {
            if (LastLocalInput + 1 >= MaxInputs) return;
            LocalInputs[++LastLocalInput] = Input;
        }
        #endregion local inputs

        #region inputs for the simulation
        // The first few frames of a round have no inputs yet, because of the input delay
        public byte GetLocalInputForFrame(int Frame)
        {
            return Frame < InputDelay ? (byte)0 : LocalInputs[InputUsedOnFrame(Frame)];
        }

        /// <summary>
        /// The other player's input for this frame, or a guess if it has not arrived: they keep holding what they held last
        /// </summary>
        public byte GetRemoteInputForFrame(int Frame)
        {
            if (Frame < InputDelay) return 0;
            int Number = InputUsedOnFrame(Frame);
            byte Input = 0;
            if (Number <= LastRemoteInput) Input = RemoteInputs[Number];
            else if (LastRemoteInput >= RoundOffset) Input = RemoteInputs[LastRemoteInput];
            UsedRemoteInputs[Number] = Input;
            return Input;
        }

        /// <summary>
        /// True if this frame will not need to be corrected: the other player's inputs up to it have all arrived
        /// </summary>
        public bool IsFrameConfirmed(int Frame)
        {
            return Frame < InputDelay || LastRemoteInput >= InputUsedOnFrame(Frame);
        }

        /// <summary>
        /// False if we have to wait for the other player before simulating this frame
        /// </summary>
        public bool CanSimulateFrame(int Frame)
        {
            if (Frame == HoldFrame) return IsFrameConfirmed(Frame);
            return IsFrameConfirmed(Frame - MaxPredictionFrames);
        }

        /// <summary>
        /// Don't simulate this frame until it is confirmed. Used for a frame that would end the round
        /// </summary>
        public void HoldUntilConfirmed(int Frame) => HoldFrame = Frame;

        public bool IsHeldFrame(int Frame) => Frame == HoldFrame;

        /// <summary>
        /// The earliest frame that was simulated with a wrong guess, or -1. Asking clears it
        /// </summary>
        public int TakeRollbackFrame()
        {
            int Frame = RollbackFrame;
            RollbackFrame = -1;
            return Frame;
        }

        /// <summary>
        /// Call when a round is over. The final frame must be confirmed, so both players get the same offset.
        /// </summary>
        public void EndRound(int FinalFrame)
        {
            // A correction can end the round a few frames in the past, when we have already sent inputs for frames that
            // will now never happen. Skip past any we could have sent, so they don't count as inputs of the next round.
            RoundOffset += FinalFrame + 1 + MaxPredictionFrames;
            while (LastLocalInput < RoundOffset - 1 && LastLocalInput + 1 < MaxInputs) AddLocalInput(0);
            RollbackFrame = -1;
            HoldFrame = -1;
            TimeSyncFrames = 0;
            TimeSyncTotal = 0;
        }

        private int InputUsedOnFrame(int Frame) => RoundOffset + Frame - InputDelay;
        #endregion inputs for the simulation

        #region network
        public FInputPacket BuildPacket()
        {
            int FirstInput = LastAckedInput + 1;
            byte[] Inputs = new byte[Math.Min(LastLocalInput - LastAckedInput, MaxInputsPerPacket)];
            Array.Copy(LocalInputs, FirstInput, Inputs, 0, Inputs.Length);
            return new FInputPacket()
            {
                FirstInput = (ushort)FirstInput,
                NextExpectedInput = (ushort)(LastRemoteInput + 1),
                Advantage = (sbyte)Math.Clamp(LastLocalInput - LastRemoteInput, sbyte.MinValue, sbyte.MaxValue),
                Inputs = Inputs,
            };
        }

        /// <param name="Packet">Packets may arrive late, twice, or in the wrong order</param>
        /// <param name="NextFrame">The next round frame we are going to simulate. 0 if a round is not being played</param>
        public void ReceivePacket(FInputPacket Packet, int NextFrame)
        {
            int Acked = Packet.NextExpectedInput - 1;
            if (Acked > LastAckedInput && Acked <= LastLocalInput) LastAckedInput = Acked;

            int Count = Packet.Inputs?.Length ?? 0;
            if (Packet.FirstInput > LastRemoteInput + 1 || Packet.FirstInput + Count > MaxInputs) return;
            if (Packet.FirstInput + Count - 1 >= LastRemoteInput) RemoteAdvantage = Packet.Advantage;

            for (int i = LastRemoteInput + 1 - Packet.FirstInput; i < Count; ++i)
            {
                int Number = Packet.FirstInput + i;
                RemoteInputs[Number] = Packet.Inputs[i];
                LastRemoteInput = Number;

                int Frame = Number - RoundOffset + InputDelay;
                bool WasSimulated = Number >= RoundOffset && Frame < NextFrame;
                if (WasSimulated && UsedRemoteInputs[Number] != RemoteInputs[Number] &&
                    (RollbackFrame < 0 || Frame < RollbackFrame))
                {
                    RollbackFrame = Frame;
                }
            }
        }

        /// <summary>
        /// Call once per frame we are about to simulate. True if we are running ahead of the other player and should
        /// skip this one to let them catch up. Otherwise the player who is ahead would have to do all the correcting.
        /// </summary>
        public bool ShouldWaitForTimeSync()
        {
            TimeSyncTotal += LastLocalInput - LastRemoteInput - RemoteAdvantage;
            if (++TimeSyncFrames < FramesPerTimeSync) return false;
            // Both sides see the same network delay, so half of the difference is how far ahead we really are
            bool IsAhead = TimeSyncTotal >= 2 * FramesPerTimeSync;
            TimeSyncFrames = 0;
            TimeSyncTotal = 0;
            return IsAhead;
        }
        #endregion network
    }
}
