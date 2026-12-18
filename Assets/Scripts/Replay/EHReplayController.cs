using System;
using EmptyHouseGames.ProjectHolo.Controllers;

namespace EmptyHouseGames.ProjectHolo.Replay
{
    /// <summary>
    /// Plays back one player of a replay. The whole match is loaded into the input history before it starts, and from
    /// there the normal controller tick sends the same button events as in the recorded match.
    /// </summary>
    public class EHReplayController : EHBaseController
    {
        /// <summary>
        /// Call this once, before the first frame of the match
        /// </summary>
        public void LoadInputs(EHReplayPlayer ReplayPlayer)
        {
            Array.Clear(InputHistory, 0, InputHistory.Length);
            Array.Copy(ReplayPlayer.Inputs, InputHistory, ReplayPlayer.Inputs.Length);
        }

        public override void TickInput()
        {
            // Intentionally left empty. Every input of the match is already in the history
        }
    }
}
