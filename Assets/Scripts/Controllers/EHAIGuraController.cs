using ProjectHolo.AIBehaviour;
using static ProjectHolo.AIBehaviour.EHAITree;
using static ProjectHolo.AIBehaviour.EAIInput;

namespace EmptyHouseGames.ProjectHolo.Controllers
{
    /// <summary>
    /// Gura CPU: rushdown. Closes distance with dashes, dodge rolls (QCB) and jump-ins, then stays in the opponent's
    /// face with strings, lows, grabs and the roll mix-up. Spends meter on EX rolls and the Great Sakamata super
    /// (QCF + Light + Special, 2 bars) after a confirmed hit. Blocks less than the other CPUs and rarely backs off.
    /// </summary>
    public class EHAIGuraController : EHAIController2_0
    {
        [UnityEngine.Header("Gura")]
        [UnityEngine.Tooltip("Inside this distance Gura goes for close pressure; outside it she closes in.")]
        [UnityEngine.SerializeField] private float PressureRange = 2.2f;
        [UnityEngine.Tooltip("Chance (0-100) that a close string ends in the super when it hits and she has 2 bars.")]
        [UnityEngine.SerializeField, UnityEngine.Range(0, 100)] private float SuperConfirmChance = 70f;

        protected override EHAINode BuildTree()
        {
            return Priority("Gura",
                CommonDefense(BurstChance: 45f, CloseBlockRange: 1.8f),

                // A hit from anything (seen with reaction delay) and 2 bars: cancel into the super while still close
                Cooldown(30, 60, Sequence("Super confirm",
                    MeterAtLeast(2), OpponentInHitstun(), InRange(0f, PressureRange + 0.5f), SelfGrounded(),
                    RollEvery(SuperConfirmChance, 30),
                    Inputs("Great Sakamata", (None, 1), (Down, 2), (DownForward, 2), (Forward, 1), (Forward | GrabButtons, 2), (None, 1)))),

                // Jumping opponent close above her: crouching heavy, or meet them in the air
                Cooldown(20, 40, Sequence("Anti-air",
                    OpponentInAir(), OpponentAbove(0.7f), InRange(0f, 2.5f), SelfFree(),
                    PickRandom("Anti-air options",
                        (3f, Press(Heavy, Down)),
                        (1f, JumpAttack(None, Light, 5))))),

                // Opponent throwing something out at range: roll under it and come out attacking
                Cooldown(45, 90, Sequence("Roll through",
                    OpponentAttacking(), OpponentGrounded(), InRange(2.8f, 7f), SelfFree(),
                    RollIn())),

                Sequence("Pressure", InRange(0f, PressureRange), SelfFree(), SelfGrounded(),
                    PickRandom("Pressure options",
                        (4f, Inputs("L > M > H", (Light, 2), (None, 7), (Medium, 2), (None, 9), (Heavy, 2), (None, 1))),
                        (3f, Inputs("cL > cM", (Down | Light, 2), (Down, 7), (Down | Medium, 2), (None, 1))),
                        (2f, Grab()),
                        (2f, Sequence("Roll cross", QCB(Light), Wait(6, 10), Press(Light))),
                        (2f, Press(Special)),
                        (1f, Sequence("Frame trap", Press(Medium), Wait(8, 14), Press(Heavy))),
                        (1f, Block(8, 18)))),

                Sequence("Close in", InRange(PressureRange, 100f), SelfFree(), SelfGrounded(),
                    PickRandom("Close in options",
                        (4f, DashForward()),
                        (2f, Sequence("Dash and poke", InRange(3f, 6f), DashForward(), Wait(4, 8), Press(Medium, Down))),
                        (2f, Sequence("Roll in", InRange(3f, 7f), RollIn())),
                        (2f, Sequence("Jump in", InRange(2.5f, 4.5f), JumpAttack(Forward, Heavy, 14))),
                        (2f, While("Walk in", C => C.Opponent.DistanceX > PressureRange, WalkForward(15, 35))))),

                Wait(2, 6));
        }

        // Dodge roll toward the opponent, then a follow-up: Light comes out as a low, any other button as a mid.
        // Uses the EX roll (Heavy) when there's a bar to spare.
        private EHAINode RollIn()
        {
            return Sequence("Roll",
                Selector("Roll type",
                    Sequence("EX roll", MeterAtLeast(1), RollEvery(30f, 60), QCB(Heavy)),
                    QCB(Medium)),
                Wait(5, 9),
                PickRandom("Roll follow-up",
                    (1f, Press(Light)),
                    (1f, Press(Medium)),
                    (0.5f, Wait(1, 1))));
        }
    }
}
