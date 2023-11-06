using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class EHStateNull : EHState
{
    public override int EvaluateExitState()
    {
        return 0;
    }
}
