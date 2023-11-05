using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "SequenceState", menuName = "StateMachine/SequenceState", order=1)]
public class EHStateSequence : EHState
{
    [SerializeField] 
    protected int RepeatingClipIndex;

    protected override void CheckMoveToNextClip()
    {
        if (CurrentIndex == RepeatingClipIndex)
        {
            return;
        }

        base.CheckMoveToNextClip();
    }

    public override bool IsEndOfState()
    {
        // Need to evaluate end of state during evaluate exit state step
        return true;
    }

    // public override int EvaluateExitState()
    // {
    //     EHTransition NextTransition = EvaluateExitTransition();
    //     if (NextTransition == null)
    //     {
    //         return 0;
    //     }
    //
    //     if (!NextTransition.HasExitTime) return NextTransition.StateId;
    //     
    //     if (CurrentIndex == RepeatingClipIndex)
    //     {
    //         CurrentIndex++;
    //         CurrentTime = 0;
    //     }
    //
    //     if (CurrentIndex >= Clips.Length) return NextTransition.StateId;
    //     if (CurrentIndex == Clips.Length - 1 && CurrentTime >= ClipTimes[CurrentIndex]) return NextTransition.StateId;
    //     return 0 ;
    // }
}
