using EmptyHouseGames.ProjectHolo.Characters;
using EmptyHouseGames.ProjectHolo.DataTables;
using EmptyHouseGames.ProjectHolo.GameplayEffects;
using EmptyHouseGames.ProjectHolo.Managers;
using EmptyHouseGames.ProjectHolo.PlayerState;
using ProjectHolo.AIBehaviour;
using ProjectHolo.AIBehaviour.LeafNode.SharedNodes;
using static ProjectHolo.AIBehaviour.EHAITree;
using static ProjectHolo.AIBehaviour.EAIInput;

namespace EmptyHouseGames.ProjectHolo.Controllers
{
    /// <summary>
    /// CPU controller driven by a behavior tree. Each character has a subclass that builds its own tree in BuildTree
    /// (see EHAIGuraController, EHAIInaController, EHAIKiaraController). Characters without one use the generic tree
    /// built here. CPUs only play local matches, so none of this is saved for rollback.
    ///
    /// Each game frame (TickInput) the controller refreshes the EHAIContext, ticks the tree, and writes the tree's
    /// input into the input history the same way a player's device input is written, with the same input delay.
    /// </summary>
    public class EHAIController2_0 : EHBaseController
    {
        #region tuning
        [UnityEngine.Header("CPU Tuning")]
        [UnityEngine.Tooltip("How many frames late the CPU sees the opponent. Higher is slower to react.")]
        [UnityEngine.SerializeField, UnityEngine.Range(0, 30)] protected int ReactionFrames = 12;
        [UnityEngine.Tooltip("Chance (0-100) to block an attack at the moment it would hit, if the CPU is free to block.")]
        [UnityEngine.SerializeField, UnityEngine.Range(0, 100)] protected float ReactionBlockChance = 40f;
        [UnityEngine.Tooltip("After a reaction block, keep holding block this many frames.")]
        [UnityEngine.SerializeField] protected int ReactionBlockHoldFrames = 16;
        #endregion tuning

        #region debug
        [UnityEngine.Header("Debug")]
        [UnityEngine.Tooltip("Print the running tree path on screen every frame.")]
        [UnityEngine.SerializeField] protected bool DebugTree;
        [UnityEngine.Tooltip("Log the tree path to the console each time it changes.")]
        [UnityEngine.SerializeField] protected bool LogPathChanges;
        [UnityEngine.Tooltip("The running tree path, updated every frame. Read-only, for watching in the inspector.")]
        [UnityEngine.SerializeField] private string CurrentTreePath;
        #endregion debug

        protected EHAIBehaviorTree BehaviorTree;
        protected readonly EHAIContext Context = new EHAIContext();
        private EHPlayableCharacter OpponentCharacter;
        private EHBaseController OpponentController;

        // Opponent snapshots by frame, so the tree can see them ReactionFrames late
        private const int OpponentHistorySize = 64;
        private readonly FAIOpponentView[] OpponentHistory = new FAIOpponentView[OpponentHistorySize];
        private int ReactionBlockFramesLeft;
        private bool WasFacingLeft;

        #region tree
        /// <summary>Override to give a character its own tree. The base version is a generic all-rounder.</summary>
        // Note: files that build trees can't have "using UnityEngine;" because UnityEngine.Light would clash with
        // EAIInput.Light. Write UnityEngine.SerializeField etc. in full instead.
        protected virtual EHAINode BuildTree()
        {
            return Priority("Generic",
                CommonDefense(),
                Sequence("Anti-air", OpponentInAir(), InRange(0f, 2.2f), OpponentAbove(0.8f), SelfFree(), Press(Heavy, Down)),
                Sequence("Close", InRange(0f, 2.2f), SelfFree(),
                    PickRandom("Close options",
                        (4f, Inputs("Light > Medium", (Light, 2), (None, 6), (Medium, 2), (None, 1))),
                        (2f, Press(Medium, Down)),
                        (1f, Grab()),
                        (2f, Block(15, 30)),
                        (1f, DashBack()))),
                Sequence("Approach", InRange(2.2f, 100f), SelfFree(),
                    PickRandom("Approach options",
                        (3f, While("Walk in", C => C.Opponent.DistanceX > 2f, WalkForward(20, 50))),
                        (2f, Sequence("Dash in", InRange(4f, 100f), DashForward())),
                        (1f, Wait(10, 25)))),
                Wait(5, 10));
        }

        #endregion tree

        #region controller overrides
        public override void OnCharacterWasPossessed()
        {
            base.OnCharacterWasPossessed();
            PossessedCharacter.CharacterDamageComponent.OnCharacterHitEarly += OnCharacterHitEarly;
        }

        public override bool TakesInputDuringCountdown() => false;

        // Called before the frame is simulated, only during InMatch. Produces this frame's input.
        public override void TickInput()
        {
            if (BehaviorTree == null && !InitializeTree()) return;

            UpdateContext();
            EAIInput Output;
            if (ReactionBlockFramesLeft > 0)
            {
                --ReactionBlockFramesLeft;
                // Keep the tree's state, but hold block until the reaction is over
                BehaviorTree.Reset(Context);
                Output = EHBlockNode.GetBlockInput(Context, EAIBlockHeight.Auto);
            }
            else
            {
                BehaviorTree.Tick(Context);
                Output = Context.Output;
            }

            TrackHeldDirections(Output);
            AssignTrueButtonInputAtFrame(CurrentFrame, Context.ToButtonInput(Output));
            UpdateDebug();
        }

        private void OnDestroy()
        {
            if (PossessedCharacter) PossessedCharacter.CharacterDamageComponent.OnCharacterHitEarly -= OnCharacterHitEarly;
            EHGameState GameState = EHGameInstance.Instance ? EHGameInstance.Instance.GameState : null;
            if (GameState && BehaviorTree != null) GameState.OnCurrentGameStateChanged -= OnMatchStateChanged;
        }
        #endregion controller overrides

        private bool InitializeTree()
        {
            EHGameState GameState = EHGameInstance.Instance.GameState;
            OpponentController = GameState.GetOpponentController(this);
            if (OpponentController == null || OpponentController.PossessedCharacter == null) return false;
            OpponentCharacter = OpponentController.PossessedCharacter;

            Context.Controller = this;
            Context.Self = PossessedCharacter;
            Context.OpponentCharacter = OpponentCharacter;
            Context.SeedRandom(EHGameInstance.Instance.GameConfig.MatchRandomSeed * 31 + PlayerNum + 1);
            BehaviorTree = new EHAIBehaviorTree(BuildTree());
            GameState.OnCurrentGameStateChanged += OnMatchStateChanged;
            return true;
        }

        private void OnMatchStateChanged(EHGameState.EMatchState NewState, EHGameState.EMatchState OldState)
        {
            if (NewState != EHGameState.EMatchState.RoundStart || BehaviorTree == null) return;
            BehaviorTree.Reset(Context);
            Context.Blackboard.Clear();
            ReactionBlockFramesLeft = 0;
            Context.BackHeldFrames = 0;
            Context.DownHeldFrames = 0;
            for (int i = 0; i < OpponentHistorySize; ++i) OpponentHistory[i] = default;
        }

        #region context
        private void UpdateContext()
        {
            int Frame = CurrentFrame;
            Context.Frame = Frame;

            // Record what the opponent looks like now, then hand the tree the view from ReactionFrames ago
            FAIOpponentView Now = MakeOpponentView(Frame);
            OpponentHistory[EHMath.Mod(Frame, OpponentHistorySize)] = Now;
            int SeenFrame = Frame - UnityEngine.Mathf.Clamp(ReactionFrames, 0, OpponentHistorySize - 1);
            FAIOpponentView Seen = OpponentHistory[EHMath.Mod(SeenFrame, OpponentHistorySize)];
            // Before enough history exists (start of round), fall back to the current view
            Context.Opponent = Seen.Frame == SeenFrame ? Seen : Now;
            // Where the opponent is relative to us is always current: the CPU can see positions instantly, it just
            // reacts late to what the opponent is doing
            Context.Opponent.OffsetX = Now.OffsetX;
            Context.Opponent.OffsetY = Now.OffsetY;
            Context.Opponent.DistanceX = Now.DistanceX;

            Context.SelfInAir = PossessedCharacter.MovementComponent.r_IsInAir;
            Context.SelfAttacking = PossessedCharacter.IsAttacking;
            GetHitstunState(PossessedCharacter, out Context.SelfInHitstun, out Context.SelfInBlockstun);
            Context.FacingLeft = PossessedCharacter.MovementComponent.r_IsFacingLeft;
            Context.MeterBars = EHPlayerState.MeterToBars(PlayerState.r_TotalMeter);
            Context.BurstAvailable = PlayerState.IsBurstAvailable();
            Context.HealthPercent = GetHealthPercent(PossessedCharacter);
        }

        private FAIOpponentView MakeOpponentView(int Frame)
        {
            FVector2 Offset = OpponentCharacter.r_Position - PossessedCharacter.r_Position;
            GetHitstunState(OpponentCharacter, out bool InHitstun, out bool Blocking);
            return new FAIOpponentView
            {
                Frame = Frame,
                OffsetX = Offset.X,
                OffsetY = Offset.Y,
                DistanceX = UnityEngine.Mathf.Abs(Offset.X),
                InAir = OpponentCharacter.MovementComponent.r_IsInAir,
                Attacking = OpponentCharacter.IsAttacking,
                InHitstun = InHitstun || Blocking,
                Blocking = Blocking,
                Crouching = OpponentController.GetVerticalAxis() < 0,
                MeterBars = OpponentController.PlayerState ? EHPlayerState.MeterToBars(OpponentController.PlayerState.r_TotalMeter) : 0,
                HealthPercent = GetHealthPercent(OpponentCharacter),
            };
        }

        private static void GetHitstunState(EHPlayableCharacter Character, out bool InHitstun, out bool InBlockstun)
        {
            InHitstun = false;
            InBlockstun = false;
            if (!Character.EffectManagerComponent.ContainsEffectOfType(EEffectType.HitStun)) return;
            EHHitstunEffect Hitstun = Character.EffectManagerComponent.GetFirstEffectOfType(EEffectType.HitStun) as EHHitstunEffect;
            InBlockstun = Hitstun && Hitstun.r_WasBlocked;
            InHitstun = !InBlockstun;
        }

        private static float GetHealthPercent(EHPlayableCharacter Character)
        {
            int Max = Character.CharacterDamageComponent.GetMaxHealth();
            return Max > 0 ? (float)Character.GetHealth() / Max : 1f;
        }

        private void TrackHeldDirections(EAIInput Output)
        {
            // A side switch flips what "back" is, which breaks a charge in game too
            if (Context.FacingLeft != WasFacingLeft) Context.BackHeldFrames = 0;
            WasFacingLeft = Context.FacingLeft;
            Context.BackHeldFrames = (Output & EAIInput.Back) != 0 ? Context.BackHeldFrames + 1 : 0;
            Context.DownHeldFrames = (Output & Down) != 0 ? Context.DownHeldFrames + 1 : 0;
        }
        #endregion context

        #region reaction block
        /// <summary>
        /// Called the moment an attack connects, before the game decides whether it was blocked. With
        /// ReactionBlockChance the CPU switches to the right block for the attack's height right now, which is how it
        /// blocks attacks faster than its reaction time. Skipped while the CPU is attacking or in hitstun.
        /// </summary>
        private void OnCharacterHitEarly(FHitData HitData)
        {
            if (BehaviorTree == null || OpponentCharacter == null) return;
            if (PossessedCharacter.IsAttacking || Context.SelfInHitstun) return;
            if (HitData.AttackHeight == EAttackHeight.Unblockable) return;
            if (!Context.Roll(ReactionBlockChance)) return;

            bool OpponentOnLeft = OpponentCharacter.r_Position.X < PossessedCharacter.r_Position.X;
            EButtonInput Block = OpponentOnLeft ? EButtonInput.Right : EButtonInput.Left;
            bool Crouch = HitData.AttackHeight == EAttackHeight.Low ||
                          (HitData.AttackHeight == EAttackHeight.Mid && !OpponentCharacter.MovementComponent.r_IsInAir);
            if (Crouch) Block |= EButtonInput.Down;

            // Replace this frame's input and the ones already queued behind the input delay
            for (int i = 0; i <= InputButtonDelay; ++i)
            {
                AssignButtonInputAtFrame(CurrentFrame + i, Block);
            }
            PossessedCharacter.CharacterInputComponent.OnPressedInputEvent(Block);
            ReactionBlockFramesLeft = ReactionBlockHoldFrames;
        }
        #endregion reaction block

        #region debug
        private void UpdateDebug()
        {
            string Path = BehaviorTree.CurrentPath;
            if (ReactionBlockFramesLeft > 0) Path = "(reaction block)";
            if (LogPathChanges && Path != CurrentTreePath)
            {
                UnityEngine.Debug.Log($"[AI P{PlayerNum + 1} {name}] frame {CurrentFrame}: {Path}");
            }
            CurrentTreePath = Path;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            if (DebugTree && EHDebugUI.Instance)
            {
                EHDebugUI.Instance.PrintMessage($"CPU P{PlayerNum + 1}: {Path}");
            }
#endif
        }
        #endregion debug
    }
}
