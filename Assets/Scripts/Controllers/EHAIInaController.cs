using ProjectHolo.AIBehaviour;
using static ProjectHolo.AIBehaviour.EHAITree;
using static ProjectHolo.AIBehaviour.EAIInput;

namespace EmptyHouseGames.ProjectHolo.Controllers
{
    /// <summary>
    /// Ina CPU: zoner. Keeps the opponent at mid range and covers the screen with her QCF and QCB specials (L/M, H for
    /// the EX version with a bar) and Special. When the opponent gets in she backs off with back dashes and jumps
    /// instead of fighting up close. Anti-airs jump-ins and spends 2 bars on the double QCF + Light super after a hit.
    /// </summary>
    public class EHAIInaController : EHAIController2_0
    {
        [UnityEngine.Header("Ina")]
        [UnityEngine.Tooltip("Ina tries to stay between these distances.")]
        [UnityEngine.SerializeField] private float PreferredRangeMin = 3.5f;
        [UnityEngine.SerializeField] private float PreferredRangeMax = 7f;
        [UnityEngine.Tooltip("Closer than this, Ina tries to get away.")]
        [UnityEngine.SerializeField] private float TooCloseRange = 2.2f;

        protected override EHAINode BuildTree()
        {
            return Priority("Ina",
                CommonDefense(BurstChance: 30f, CloseBlockRange: 2.8f),

                Cooldown(40, 80, Sequence("Super confirm",
                    MeterAtLeast(2), OpponentInHitstun(), InRange(0f, PreferredRangeMax), SelfGrounded(),
                    DoubleQCF(Light))),

                Cooldown(25, 45, Sequence("Anti-air",
                    OpponentInAir(), OpponentAbove(0.6f), InRange(0f, 3f), SelfFree(), SelfGrounded(),
                    PickRandom("Anti-air options",
                        (3f, Press(Heavy)),
                        (2f, Press(Special)),
                        (1f, Sequence("Air super", MeterAtLeast(2), Jump(Back), Wait(4, 6), DoubleQCF(Light)))))),

                // Opponent is in her face: get out, poke them away, or (sometimes) stand and block
                Sequence("Too close", InRange(0f, TooCloseRange), SelfFree(), SelfGrounded(),
                    PickRandom("Escape options",
                        (4f, DashBack()),
                        (2f, Sequence("Jump back", JumpAttack(Back, Special, 10))),
                        (2f, Inputs("cL > M", (Down | Light, 2), (Down, 7), (Medium, 2), (None, 1))),
                        (1f, Grab()),
                        (2f, Block(12, 24)))),

                // Mid range: her zone. Throw specials with pauses so she isn't a pure spam machine.
                Sequence("Zone", InRange(TooCloseRange, PreferredRangeMax + 1.5f), SelfFree(), SelfGrounded(),
                    PickRandom("Zone options",
                        (3f, Cooldown(30, 60, QCF(Light))),
                        (2f, Cooldown(40, 70, QCF(Medium))),
                        (1f, Cooldown(90, 150, Sequence("EX QCF", MeterAtLeast(1), QCF(Heavy)))),
                        (2f, Cooldown(50, 90, QCB(Light))),
                        (1f, Cooldown(60, 110, QCB(Medium))),
                        (1f, Cooldown(120, 180, Sequence("EX QCB", MeterAtLeast(1), QCB(Heavy)))),
                        (2f, Cooldown(35, 60, Press(Special))),
                        (2f, Sequence("Back off", InRange(0f, PreferredRangeMin), WalkBack(15, 30))),
                        (1f, Wait(6, 15)))),

                // Opponent is far: walk to the edge of her range, sometimes set up from full screen
                Sequence("Far", InRange(PreferredRangeMax + 1.5f, 100f), SelfFree(), SelfGrounded(),
                    PickRandom("Far options",
                        (3f, While("Walk in", C => C.Opponent.DistanceX > PreferredRangeMax, WalkForward(20, 40))),
                        (1f, Cooldown(60, 100, QCB(Light))),
                        (1f, Wait(15, 30)))),

                Wait(2, 6));
        }
    }
}
