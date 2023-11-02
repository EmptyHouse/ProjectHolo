using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Serialization;

[CreateAssetMenu(fileName = "ChargeState", menuName = "StateMachine/ChargeState", order = 1)]
public class EHStateCharge : EHStateSequence
{
    [FormerlySerializedAs("AlternateRepeatingClip")] [SerializeField]
    private AnimationClip[] AlternateRepeatingClips;
    [FormerlySerializedAs("AlternatingProperty")] [SerializeField]
    private string AlternatingPropertyName;

    private int[] AlternatingClipIds;
    private int PropertyId;
    protected override void Awake()
    {
        base.Awake();
        if (AlternateRepeatingClips == null) return;
        
        AlternatingClipIds = new int[AlternateRepeatingClips.Length + 1];
        PropertyId = Animator.StringToHash(AlternatingPropertyName);
        AlternatingClipIds[0] = Animator.StringToHash(Clips[RepeatingClipIndex].name);
        for (int i = 0; i < AlternateRepeatingClips.Length; ++i)
        {
            AlternatingClipIds[i + 1] = Animator.StringToHash(AlternateRepeatingClips[i].name);
        }
    }


    protected override int GetCurrentClipId()
    {
        if (CurrentIndex != RepeatingClipIndex)
        {
            return base.GetCurrentClipId();
        }
    
        int PropertyValue = StateMachine.GetAnimProperty(PropertyId).IntValue;
        EHDebugUI.Instance.PrintMessage($"Property Value {PropertyValue}");
        return AlternatingClipIds[EHMath.Mod(PropertyValue, AlternatingClipIds.Length)];
    }
}
