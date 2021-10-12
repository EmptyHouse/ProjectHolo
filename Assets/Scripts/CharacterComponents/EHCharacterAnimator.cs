using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class EHCharacterAnimator : MonoBehaviour, ITickable, ISerializable
{
    [System.Serializable]
    private class CharacterAnimatorState : EHStateHolder
    {
        public float ScaledTime;
        public float FrameTime;
        public int AnimationClipID;
    }

    public float ScaledTime { get { return animatorState.ScaledTime; } set { animatorState.ScaledTime = value; } }

    private CharacterAnimatorState animatorState;
    private Animator CharacterAnimator;

    #region monobehaviour methods
    private void Awake()
    {
        CharacterAnimator = GetComponent<Animator>();
    }
    #endregion monobehaviour methods

    #region override methods
    public void Tick()
    {
        CharacterAnimator.Update(EHTime.DeltaTime * ScaledTime);
        
    }

    public EHStateHolder SaveStateHolder()
    {
        AnimatorStateInfo stateInfo = CharacterAnimator.GetCurrentAnimatorStateInfo(0);
        animatorState.AnimationClipID = stateInfo.fullPathHash;
        animatorState.FrameTime = stateInfo.normalizedTime;
        return animatorState;
    }

    public void LoadStateHolder(EHStateHolder ReloadedState)
    {
        animatorState = (CharacterAnimatorState) ReloadedState;
        CharacterAnimator.Play(animatorState.AnimationClipID, 0, animatorState.FrameTime);
    }
    #endregion override methods
}
