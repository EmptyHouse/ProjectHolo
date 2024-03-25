using System.Collections;
using System.Collections.Generic;
using EmptyHouseGames.ProjectHolo.AI;
using UnityEngine;

public class EHAIController2_0 : EHBaseController
{
    private EHAIStateMachine AIStateMachine;
    protected override void Awake()
    {
        base.Awake();
        AIStateMachine = GetComponent<EHAIStateMachine>();
    }

    public override void Tick()
    {
        base.Tick();
        AIStateMachine.TickStateMachine();
    }
}
