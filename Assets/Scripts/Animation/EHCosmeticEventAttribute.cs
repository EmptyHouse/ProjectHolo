using System;

namespace EmptyHouseGames.ProjectHolo.Animation
{
    /// <summary>
    /// Marks a method that animation events call as cosmetic (sound, visual effects, camera shake): EHStateMachine skips
    /// it while the game mode re-simulates frames during a rollback, so it plays once, not on every re-simulation.
    /// Leave it off anything that changes game state (spawning, despawning, velocity, triggers): those must run on every
    /// re-simulated frame or the simulation diverges
    /// </summary>
    [AttributeUsage(AttributeTargets.Method, Inherited = true)]
    public sealed class EHCosmeticEventAttribute : Attribute
    {
    }
}
