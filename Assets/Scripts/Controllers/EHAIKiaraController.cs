using ProjectHolo.AIBehaviour;
using static ProjectHolo.AIBehaviour.EHAITree;
using static ProjectHolo.AIBehaviour.EAIInput;

namespace EmptyHouseGames.ProjectHolo.Controllers
{
    /// <summary>
    /// Kiara CPU: defensive charge character. Sits in a crouch-block (down-back), which charges both of her charge
    /// moves, and waits for the opponent to commit: back-then-forward + button at range, down-then-up + button against
    /// jump-ins, and her parry (Special) against attacks up close. Pokes with crouching normals when the opponent is
    /// in range and spends 2 bars on the half circle forward + Light super after a hit.
    /// </summary>
    public class EHAIKiaraController : EHAIController2_0
    {
        [UnityEngine.Header("Kiara")]
        [UnityEngine.Tooltip("Chance (0-100) to parry instead of block when the opponent attacks up close.")]
        [UnityEngine.SerializeField, UnityEngine.Range(0, 100)] private float ParryChance = 35f;
        [UnityEngine.Tooltip("Inside this distance Kiara pokes; outside it she charges and zones.")]
        [UnityEngine.SerializeField] private float PokeRange = 2.4f;
        [UnityEngine.Tooltip("At range, weight of throwing the back-forward charge move when the charge is already built (the other options add up to 10).")]
        [UnityEngine.SerializeField] private float ChargedThrowWeight = 1.5f;
        [UnityEngine.Tooltip("At range, weight of crouching on purpose until the charge is built and then throwing it.")]
        [UnityEngine.SerializeField] private float SitAndChargeWeight = 1f;
        [UnityEngine.Tooltip("Chance (0-100) to throw the charge move after turtling in a crouch-block.")]
        [UnityEngine.SerializeField, UnityEngine.Range(0, 100)] private float TurtleThrowChance = 60f;

        protected override EHAINode BuildTree()
        {
            return Priority("Kiara",
                Cooldown(40, 40, Sequence("Burst", SelfInHitstun(), BurstReady(),
                    RollEvery(30f, 45), Wait(4, 12), Burst())),

                // Opponent attacks up close: parry (a read, so on a cooldown) or crouch-block, which keeps the charge
                Sequence("Defend", OpponentAttacking(), InRange(0f, 2.8f), If("Not attacking", C => !C.SelfAttacking),
                    Selector("Parry or block",
                        Cooldown(50, 90, Sequence("Parry", RollEvery(ParryChance, 30), Press(Special))),
                        Block(10, 20))),

                Cooldown(40, 80, Sequence("Super confirm",
                    MeterAtLeast(2), OpponentInHitstun(), InRange(0f, PokeRange + 0.6f), SelfGrounded(),
                    HCF(Light))),

                // Jump-in: down-up charge uppercut if charged, otherwise block it
                Sequence("Anti-air", OpponentInAir(), InRange(0f, 3.2f), SelfFree(), SelfGrounded(),
                    Selector("Anti-air options",
                        Sequence("Uppercut", If("Down charged", C => C.DownHeldFrames >= 66),
                            PickRandom("Uppercut strength",
                                (3f, Charge(Up, Light)),
                                (2f, Charge(Up, Medium)),
                                (1f, Sequence("EX uppercut", MeterAtLeast(1), Charge(Up, Heavy))))),
                        Block(10, 20))),

                Sequence("Poke", InRange(0f, PokeRange), SelfFree(), SelfGrounded(),
                    PickRandom("Poke options",
                        // Crouching normals are done from down-back so the charge isn't lost
                        (3f, Press(Medium, DownBack)),
                        (2f, Inputs("cL > cL > cM", (DownBack | Light, 2), (DownBack, 6), (DownBack | Light, 2), (DownBack, 6), (DownBack | Medium, 2), (DownBack, 1))),
                        (2f, Press(Heavy)),
                        (1f, Grab()),
                        (3f, Block(15, 35)),
                        (1f, DashBack()))),

                // Mid/long range: the charge move is one option among several. She throws it when a crouch-block
                // has already built the charge, and only sometimes sits down on purpose to build one; otherwise she
                // walks or dashes in, jumps in, or waits standing like a player would
                Sequence("Zone", InRange(PokeRange, 100f), SelfFree(), SelfGrounded(),
                    PickRandom("Zone options",
                        (ChargedThrowWeight, Sequence("Charged throw", If("Back charged", C => C.BackHeldFrames >= 66), ChargeThrow())),
                        (SitAndChargeWeight, Cooldown(150, 240, Sequence("Sit and charge", Charge(Forward, Light)))),
                        (3f, Sequence("Walk in", InRange(PokeRange + 0.5f, 100f), WalkForward(15, 35))),
                        (2f, Sequence("Dash in", InRange(3.5f, 100f), DashForward())),
                        (1f, Sequence("Jump in", InRange(2.8f, 4.5f), JumpAttack(Forward, Heavy, 14))),
                        // Turtle in a crouch-block long enough to charge, then sometimes throw it
                        (2f, Sequence("Turtle", Wait(30, 60, DownBack), Chance(TurtleThrowChance, ChargeThrow()))),
                        (1f, Wait(10, 25)),
                        (1f, Sequence("Back off", InRange(0f, 4f), WalkBack(15, 30))))),

                // Whatever else is going on, sit in a crouch-block so the charge keeps building
                Wait(4, 10, DownBack));
        }

        // Back-then-forward charge move, mostly Light, on cooldowns so she doesn't spam it
        private static EHAINode ChargeThrow()
        {
            return PickRandom("Charge strength",
                (3f, Cooldown(80, 140, Charge(Forward, Light))),
                (2f, Cooldown(100, 160, Charge(Forward, Medium))),
                (1f, Cooldown(180, 260, Sequence("EX charge", MeterAtLeast(1), Charge(Forward, Heavy)))));
        }
    }
}
