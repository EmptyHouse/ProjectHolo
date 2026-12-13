using System;
using ProjectHolo.AIBehaviour.CompositeNode;
using ProjectHolo.AIBehaviour.DecoratorNode;
using ProjectHolo.AIBehaviour.LeafNode;
using ProjectHolo.AIBehaviour.LeafNode.SharedNodes;
using static ProjectHolo.AIBehaviour.EAIInput;

namespace ProjectHolo.AIBehaviour
{
    /// <summary>
    /// Short builder functions for writing CPU trees in code. Add "using static ProjectHolo.AIBehaviour.EHAITree;" and
    /// "using static ProjectHolo.AIBehaviour.EAIInput;" to write trees like:
    ///
    ///     Priority("Gura",
    ///         Sequence("Anti-air", OpponentInAir(), InRange(0f, 2.5f), Press(Heavy, Down)),
    ///         Sequence("Poke", InRange(1.5f, 3f), Press(Medium)));
    ///
    /// Every node takes a name first; it is what the debug path shows.
    /// All distances are in world units, all times in game frames (60 per second).
    /// </summary>
    public static class EHAITree
    {
        #region composites and decorators
        /// <summary>Re-checks children from the top every frame; a higher one that can run interrupts a lower one.</summary>
        public static EHAINode Priority(string Name, params EHAINode[] Children) => new EHPriorityNode(Name, Children);
        /// <summary>Runs children in order; stops at the first that fails.</summary>
        public static EHAINode Sequence(string Name, params EHAINode[] Children) => new EHSequencerNode(Name, Children);
        /// <summary>Tries children in order until one succeeds.</summary>
        public static EHAINode Selector(string Name, params EHAINode[] Children) => new EHSelectorNode(Name, Children);
        /// <summary>Picks one child by weight, e.g. PickRandom("Mix", (3, Low), (1, Grab)).</summary>
        public static EHAINode PickRandom(string Name, params (float Weight, EHAINode Node)[] Options) => new EHWeightedRandomNode(Name, Options);
        /// <summary>Runs Child only while Condition holds; aborts it when it stops holding.</summary>
        public static EHAINode While(string Name, Func<EHAIContext, bool> Condition, EHAINode Child) => new EHInterrupterNode(Name, Condition, Child);
        /// <summary>After Child is used, it can't run again for MinFrames..MaxFrames.</summary>
        public static EHAINode Cooldown(int MinFrames, int MaxFrames, EHAINode Child) => new EHCooldownNode($"Cooldown {MinFrames}-{MaxFrames}", MinFrames, MaxFrames, Child);
        /// <summary>
        /// Percent% chance to run Child each time it is entered. Inside a Priority node it is re-rolled every frame
        /// until it passes, so wrap it in a Cooldown or use it inside a Sequence that only starts now and then.
        /// </summary>
        public static EHAINode Chance(float Percent, EHAINode Child) => new EHChanceNode($"{Percent:0}%", Percent, Child);
        public static EHAINode Repeat(int Count, EHAINode Child) => new EHRepeaterNode($"Repeat x{Count}", Count, Child);
        public static EHAINode Not(EHAINode Child) => new EHInverterNode("Not", Child);
        #endregion composites and decorators

        #region conditions
        public static EHAINode If(string Name, Func<EHAIContext, bool> Condition) => new EHConditionalNode(Name, Condition);
        /// <summary>
        /// Random check that passes Percent% of the time and only re-rolls every Frames frames. Use this instead of a
        /// plain random If inside Priority nodes (those re-roll every frame).
        /// </summary>
        public static EHAINode RollEvery(float Percent, int Frames) => new EHRollEveryNode($"{Percent:0}% roll", Percent, Frames);
        /// <summary>Opponent is between Min and Max units away horizontally.</summary>
        public static EHAINode InRange(float Min, float Max) =>
            If($"Range {Min:0.#}-{Max:0.#}", C => C.Opponent.DistanceX >= Min && C.Opponent.DistanceX <= Max);
        public static EHAINode OpponentAttacking() => If("Opponent attacking", C => C.Opponent.Attacking);
        public static EHAINode OpponentInAir() => If("Opponent in air", C => C.Opponent.InAir);
        public static EHAINode OpponentGrounded() => If("Opponent grounded", C => !C.Opponent.InAir);
        public static EHAINode OpponentInHitstun() => If("Opponent in hitstun", C => C.Opponent.InHitstun && !C.Opponent.Blocking);
        public static EHAINode OpponentBlocking() => If("Opponent blocking", C => C.Opponent.Blocking);
        public static EHAINode OpponentAbove(float MinHeight) => If($"Opponent above {MinHeight:0.#}", C => C.Opponent.OffsetY >= MinHeight);
        public static EHAINode SelfGrounded() => If("Grounded", C => !C.SelfInAir);
        public static EHAINode SelfInAir() => If("In air", C => C.SelfInAir);
        public static EHAINode SelfInHitstun() => If("In hitstun", C => C.SelfInHitstun);
        public static EHAINode SelfFree() => If("Free", C => !C.SelfInHitstun && !C.SelfInBlockstun && !C.SelfAttacking);
        public static EHAINode MeterAtLeast(int Bars) => If($"Meter >= {Bars}", C => C.MeterBars >= Bars);
        public static EHAINode BurstReady() => If("Burst ready", C => C.BurstAvailable);
        public static EHAINode HealthBelow(float Percent) => If($"Health < {Percent:0}%", C => C.HealthPercent * 100f < Percent);
        public static EHAINode OpponentHealthBelow(float Percent) => If($"Opponent health < {Percent:0}%", C => C.Opponent.HealthPercent * 100f < Percent);
        #endregion conditions

        #region actions
        /// <summary>Plays inputs in order, e.g. Inputs("Jump in", (UpForward, 3), (None, 10), (Heavy, 2)).</summary>
        public static EHAINode Inputs(string Name, params FAIInputStep[] Steps) => new EHInputSequenceNode(Name, Steps);
        /// <summary>Stand still (or hold Input) for MinFrames..MaxFrames.</summary>
        public static EHAINode Wait(int MinFrames, int MaxFrames, EAIInput Input = None) =>
            new EHWaitNode(Input == None ? $"Wait {MinFrames}-{MaxFrames}" : $"Hold {Input} {MinFrames}-{MaxFrames}", MinFrames, MaxFrames, Input);
        public static EHAINode WalkForward(int MinFrames, int MaxFrames) => new EHWaitNode("Walk forward", MinFrames, MaxFrames, Forward);
        public static EHAINode WalkBack(int MinFrames, int MaxFrames) => new EHWaitNode("Walk back", MinFrames, MaxFrames, Back);
        public static EHAINode Block(int MinFrames, int MaxFrames, EAIBlockHeight Height = EAIBlockHeight.Auto) =>
            new EHBlockNode($"Block {Height}", MinFrames, MaxFrames, Height);

        /// <summary>Press a button (with an optional direction), e.g. Press(Heavy, Down) for crouching heavy.</summary>
        public static EHAINode Press(EAIInput Button, EAIInput Direction = None) =>
            Inputs(Direction == None ? $"{Button}" : $"{Direction}+{Button}", (Direction | Button, 2), (Direction, 1));
        public static EHAINode Grab() => Inputs("Grab", (EAIInput.GrabButtons, 2), (None, 1));
        public static EHAINode Burst() => Inputs("Burst", (EAIInput.BurstButtons, 2), (None, 1));
        public static EHAINode DashForward() => Inputs("Dash forward", (None, 1), (Forward, 1), (None, 1), (Forward, 2));
        public static EHAINode DashBack() => Inputs("Dash back", (None, 1), (Back, 1), (None, 1), (Back, 2));
        /// <summary>Jump with Direction None (straight up), Forward or Back.</summary>
        public static EHAINode Jump(EAIInput Direction = None) => Inputs($"Jump {Direction}", (Up | Direction, 3), (None, 1));
        /// <summary>Jump, wait AttackDelay frames, then press Button: a jump-in or air attack.</summary>
        public static EHAINode JumpAttack(EAIInput Direction, EAIInput Button, int AttackDelay) =>
            Inputs($"Jump {Direction} > {Button}", (Up | Direction, 3), (Direction, Math.Max(1, AttackDelay - 3)), (Button, 2), (None, 1));

        /// <summary>Quarter circle forward + Button.</summary>
        public static EHAINode QCF(EAIInput Button) =>
            Inputs($"QCF+{Button}", (None, 1), (Down, 2), (DownForward, 2), (Forward, 1), (Forward | Button, 2), (None, 1));
        /// <summary>Quarter circle back + Button.</summary>
        public static EHAINode QCB(EAIInput Button) =>
            Inputs($"QCB+{Button}", (None, 1), (Down, 2), (DownBack, 2), (EAIInput.Back, 1), (EAIInput.Back | Button, 2), (None, 1));
        /// <summary>Two quarter circles forward + Button.</summary>
        public static EHAINode DoubleQCF(EAIInput Button) =>
            Inputs($"QCFx2+{Button}", (None, 1), (Down, 2), (DownForward, 2), (Forward, 2), (None, 1),
                (Down, 2), (DownForward, 2), (Forward, 1), (Forward | Button, 2), (None, 1));
        /// <summary>Half circle forward (back, down-back, down, down-forward, forward) + Button.</summary>
        public static EHAINode HCF(EAIInput Button) =>
            Inputs($"HCF+{Button}", (None, 1), (EAIInput.Back, 2), (DownBack, 2), (Down, 2), (DownForward, 2), (Forward, 1),
                (Forward | Button, 2), (None, 1));

        /// <summary>
        /// Charge move: hold HeldInput until charged, then press ReleaseDirection + Button. Releasing Forward needs Back
        /// charge, releasing Up needs Down charge. HeldInput defaults to DownBack, which crouch-blocks while charging
        /// both ways; charge already built by earlier leaves holding the same direction counts. ChargeFrames includes
        /// the input delay (the game wants 60 frames).
        /// </summary>
        public static EHAINode Charge(EAIInput ReleaseDirection, EAIInput Button, EAIInput HeldInput = DownBack,
            int ChargeFrames = 66, int MaxChargeTime = 150)
        {
            EAIInput Needed = None;
            if ((ReleaseDirection & Forward) != 0) Needed |= EAIInput.Back;
            if ((ReleaseDirection & Up) != 0) Needed |= Down;
            return Sequence($"Charge {ReleaseDirection}+{Button}",
                new EHHoldChargeNode($"Hold {HeldInput}", HeldInput, Needed, ChargeFrames, MaxChargeTime),
                // One neutral frame first: the game fires press events before release events in the same frame, so
                // going straight from the charge to the release direction checks the charge before the held
                // direction counts as released, and the move comes out as a plain normal instead
                Inputs($"{ReleaseDirection}+{Button}", (None, 1), (ReleaseDirection | Button, 2), (None, 1)));
        }
        #endregion actions

        #region shared branches
        /// <summary>
        /// Burst out of combos and block when the opponent attacks up close. Put it first in a character's Priority.
        /// </summary>
        public static EHAINode CommonDefense(float BurstChance = 35f, float CloseBlockRange = 2.6f)
        {
            return Selector("Defense",
                Cooldown(40, 40, Sequence("Burst", SelfInHitstun(), BurstReady(),
                    RollEvery(BurstChance, 45), Wait(4, 12), Burst())),
                Sequence("Block close attack", OpponentAttacking(), InRange(0f, CloseBlockRange),
                    If("Not attacking", C => !C.SelfAttacking), Block(10, 20)));
        }
        #endregion shared branches
    }
}
