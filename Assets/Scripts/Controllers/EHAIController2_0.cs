using UnityEngine;

public class EHAIController2_0 : EHBaseController
{
    [SerializeField] private int TickRate = 10;
    private int FramesPassed;
    
    public override void Tick()
    {
        base.Tick();
        if (FramesPassed >= TickRate)
        {
            
        }
        FramesPassed++;
    }
}
