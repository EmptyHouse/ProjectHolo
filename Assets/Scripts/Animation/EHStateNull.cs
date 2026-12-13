using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace EmptyHouseGames.ProjectHolo.Animation
{
    public class EHStateNull : EHState
    {
        public override int EvaluateExitState()
        {
            return 0;
        }
    }
}

