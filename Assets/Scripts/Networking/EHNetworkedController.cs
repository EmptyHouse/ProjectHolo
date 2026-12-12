using EmptyHouseGames.ProjectHolo.Controllers;

namespace EmptyHouseGames.ProjectHolo.Network
{
    /// <summary>
    /// The other player in an online match
    /// </summary>
    public class EHNetworkedController : EHBaseController
    {
        public override void TickInput()
        {
            // Intentionally left empty. EHNetworkedGameMode_DelayBased assigns our inputs, both real and guessed
        }
    }
}
