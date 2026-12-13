using System;
using System.Collections.Generic;
using System.Text;
using EmptyHouseGames.ProjectHolo.Characters;
using EmptyHouseGames.ProjectHolo.Controllers;

namespace ProjectHolo.AIBehaviour
{
    /// <summary>
    /// Inputs written relative to the direction the CPU is facing. Same bit layout as EHBaseController.EButtonInput,
    /// with Left/Right replaced by Back/Forward, so QCF is Down, Down | Forward, Forward no matter which side we are on.
    /// </summary>
    [Flags]
    public enum EAIInput : byte
    {
        None = 0x00,
        Up = 0x01,
        Down = 0x02,
        Back = 0x04,
        Forward = 0x08,
        Light = 0x10,
        Medium = 0x20,
        Heavy = 0x40,
        Special = 0x80,

        DownBack = Down | Back,
        DownForward = Down | Forward,
        UpBack = Up | Back,
        UpForward = Up | Forward,
        GrabButtons = Light | Special,
        BurstButtons = Light | Medium | Heavy | Special,
        Directions = Up | Down | Back | Forward,
        Buttons = Light | Medium | Heavy | Special,
    }

    /// <summary>What the CPU knows about the opponent on a given frame.</summary>
    public struct FAIOpponentView
    {
        public int Frame;
        // Absolute horizontal distance between the two characters
        public float DistanceX;
        // Opponent position minus our position
        public float OffsetX;
        public float OffsetY;
        public bool InAir;
        public bool Attacking;
        public bool InHitstun;
        // In hitstun from an attack they blocked
        public bool Blocking;
        public bool Crouching;
        public int MeterBars;
        public float HealthPercent;
    }

    /// <summary>
    /// Everything a tree reads and writes on one tick. The controller refreshes it before ticking the tree.
    /// Opponent is what the CPU "sees": the opponent as they were ReactionFrames ago, so it reacts at human speed.
    /// The Self fields are current.
    /// </summary>
    public class EHAIContext
    {
        public EHAIController2_0 Controller;
        public EHPlayableCharacter Self;
        public EHPlayableCharacter OpponentCharacter;
        public readonly EHBlackboard Blackboard = new EHBlackboard();

        public int Frame;
        public FAIOpponentView Opponent;
        public bool SelfInAir;
        public bool SelfAttacking;
        public bool SelfInHitstun;
        public bool SelfInBlockstun;
        public bool FacingLeft;
        public int MeterBars;
        public bool BurstAvailable;
        public float HealthPercent;
        // How many frames in a row our output has held Back / Down (used for charge moves)
        public int BackHeldFrames;
        public int DownHeldFrames;

        // The input the tree wants on this frame, relative to facing. Action leaves OR into this.
        public EAIInput Output;

        #region random
        private Random Rng = new Random(0);

        public void SeedRandom(int Seed) => Rng = new Random(Seed);
        // Inclusive min, exclusive max
        public int RandomRange(int Min, int Max) => Max <= Min ? Min : Rng.Next(Min, Max);
        public float RandomValue() => (float)Rng.NextDouble();
        // True Percent% of the time
        public bool Roll(float Percent) => Rng.NextDouble() * 100.0 < Percent;
        #endregion random

        #region input
        public bool OpponentIsOnLeft => Opponent.OffsetX < 0f;

        /// <summary>Converts a facing-relative input into the controller's absolute buttons.</summary>
        public EHBaseController.EButtonInput ToButtonInput(EAIInput Input) => ToButtonInput(Input, FacingLeft);

        public static EHBaseController.EButtonInput ToButtonInput(EAIInput Input, bool FacingLeft)
        {
            byte Bits = (byte)Input;
            if (FacingLeft)
            {
                bool Back = (Bits & (byte)EAIInput.Back) != 0;
                bool Forward = (Bits & (byte)EAIInput.Forward) != 0;
                Bits &= unchecked((byte)~(EAIInput.Back | EAIInput.Forward));
                if (Back) Bits |= (byte)EHBaseController.EButtonInput.Right;
                if (Forward) Bits |= (byte)EHBaseController.EButtonInput.Left;
            }
            return (EHBaseController.EButtonInput)Bits;
        }

        /// <summary>
        /// Back relative to where the opponent actually is (not our facing). Blocking uses this so we block the right
        /// way during cross-ups and while turning around.
        /// </summary>
        public EAIInput AwayFromOpponent()
        {
            bool AwayIsLeft = !OpponentIsOnLeft;
            return AwayIsLeft == FacingLeft ? EAIInput.Forward : EAIInput.Back;
        }
        #endregion input

        #region debug path
        private readonly List<EHAINode> NodeStack = new List<EHAINode>();
        private readonly StringBuilder PathBuilder = new StringBuilder();
        public string RunningPath { get; private set; } = "";

        public void BeginTick()
        {
            NodeStack.Clear();
            RunningPath = "";
            Output = EAIInput.None;
        }

        public void PushNode(EHAINode Node) => NodeStack.Add(Node);
        public void PopNode() => NodeStack.RemoveAt(NodeStack.Count - 1);

        public void RecordRunningPath()
        {
            PathBuilder.Clear();
            for (int i = 0; i < NodeStack.Count; ++i)
            {
                if (i > 0) PathBuilder.Append(" > ");
                PathBuilder.Append(NodeStack[i].Name);
            }
            RunningPath = PathBuilder.ToString();
        }
        #endregion debug path
    }
}
