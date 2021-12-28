using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using EmptyHouseGames.ProjectHolo;

public class EHCharacterAnimator : EHBaseActorComponent, ITickable, ISerializable
{
    #region enums
    private enum EPropertyType
    {
        Bool,
        Int,
        Float,
    }

    private enum EAnimatorState
    {
        Normal,
        Freeze,
    }
    #endregion enums
    [System.Serializable]
    private class EHCharacterAnimatorState : EHStateHolder
    {
        public float ScaledTime = 1;
        public float NormalizedTime = 0;
        public int AnimationClipID = 0;
        public int DrawOrder = 0;

        // The number of frames that we will freeze our character
        public EAnimatorState CurrentAnimatorState = EAnimatorState.Normal;
        public int FreezeFramesRemaining = 0;

        // May rethink this. Potentially want to add a Parameter class that holds these values so we only have one dictionary
        public Dictionary<int, int> PropertyStateMap { get; set; } = new Dictionary<int, int>();
        public Dictionary<int, bool> BoolStateMap { get; set; } = new Dictionary<int, bool>();
        public Dictionary<int, int> IntStateMap { get; set; } = new Dictionary<int, int>();
        public Dictionary<int, float> FloatStateMap { get; set; } = new Dictionary<int, float>();

    }
    private EHCharacterAnimatorState animatorState = new EHCharacterAnimatorState();

    private Animator CharacterAnimator;
    private SpriteRenderer CharacterSprite;
    

    #region monobehaviour methods
    protected override void Awake()
    {
        base.Awake();
        CharacterAnimator = GetComponent<Animator>();
        CharacterSprite = GetComponentInChildren<SpriteRenderer>();
        CharacterAnimator.enabled = false;
        foreach (AnimatorControllerParameter parameter in CharacterAnimator.parameters)
        {
            switch (parameter.type)
            {
                case AnimatorControllerParameterType.Bool:
                case AnimatorControllerParameterType.Trigger:
                    animatorState.BoolStateMap.Add(parameter.nameHash, parameter.defaultBool);
                    break;
                case AnimatorControllerParameterType.Int:
                    animatorState.IntStateMap.Add(parameter.nameHash, parameter.defaultInt);
                    break;
                case AnimatorControllerParameterType.Float:
                    animatorState.FloatStateMap.Add(parameter.nameHash, parameter.defaultFloat);
                    break;
            }
        }

    }
    #endregion monobehaviour methods

    #region override methods
    public void Tick()
    {
        CharacterAnimator.Update(ActorDeltaTime);
        switch (animatorState.CurrentAnimatorState)
        {
            case EAnimatorState.Freeze: UpdateHitFreezeLogic(); break;
        }
    }

    MonoBehaviour ITickable.BaseBehaviour { get { return this; } }

    public EHStateHolder SaveStateHolder()
    {
        AnimatorStateInfo stateInfo = CharacterAnimator.GetCurrentAnimatorStateInfo(0);
        animatorState.AnimationClipID = stateInfo.fullPathHash;
        animatorState.NormalizedTime = stateInfo.normalizedTime;
        foreach (AnimatorControllerParameter parameter in CharacterAnimator.parameters)
        {
            switch (parameter.type)
            {
                case AnimatorControllerParameterType.Bool:
                case AnimatorControllerParameterType.Trigger:
                    animatorState.BoolStateMap[parameter.nameHash] = CharacterAnimator.GetBool(parameter.nameHash);
                    break;
                case AnimatorControllerParameterType.Int:
                    animatorState.IntStateMap[parameter.nameHash] = CharacterAnimator.GetInteger(parameter.nameHash);
                    break;
                case AnimatorControllerParameterType.Float:
                    animatorState.FloatStateMap[parameter.nameHash] = CharacterAnimator.GetFloat(parameter.nameHash);
                    break;
            }
        }
        return animatorState;
    }

    public void LoadStateHolder(EHStateHolder ReloadedState)
    {
        animatorState = (EHCharacterAnimatorState) ReloadedState;
        SetAnimatorState(animatorState.CurrentAnimatorState);
        CharacterAnimator.Play(animatorState.AnimationClipID, 0, animatorState.NormalizedTime);
        CharacterAnimator.Update(0);
        foreach (AnimatorControllerParameter parameter in CharacterAnimator.parameters)
        {
            switch (parameter.type)
            {
                case AnimatorControllerParameterType.Bool:
                    CharacterAnimator.SetBool(parameter.nameHash, animatorState.BoolStateMap[parameter.nameHash]);
                    break;
                case AnimatorControllerParameterType.Trigger:
                    if (animatorState.BoolStateMap[parameter.nameHash]) CharacterAnimator.SetTrigger(parameter.nameHash);
                    else                                                CharacterAnimator.ResetTrigger(parameter.nameHash);
                    break;
                case AnimatorControllerParameterType.Int:
                    CharacterAnimator.SetInteger(parameter.nameHash, animatorState.IntStateMap[parameter.nameHash]);
                    break;
                case AnimatorControllerParameterType.Float:
                    CharacterAnimator.SetFloat(parameter.nameHash, animatorState.FloatStateMap[parameter.nameHash]);
                    break;
            }
        }
    }
    #endregion override methods

    #region getter/setter methods
    public void SetDrawOrder(int DrawOrder)
    {
        if (CharacterSprite == null)
        {
            return;
        }
        if (CharacterSprite.sortingOrder == DrawOrder)
        {
            return;
        }
        CharacterSprite.sortingOrder = DrawOrder;
    }

    public void SetBool(int Id, bool Value)
    {
        CharacterAnimator.SetBool(Id, Value);
    }

    public void SetInteger(int Id, int Value)
    {
        CharacterAnimator.SetInteger(Id, Value);
    }

    public void SetFloat(int Id, float Value)
    {
        CharacterAnimator.SetFloat(Id, Value);
    }

    public void SetTrigger(int Id)
    {
        CharacterAnimator.SetTrigger(Id);
    }

    public void ResetTrigger(int Id)
    {
        CharacterAnimator.ResetTrigger(Id);
    }

    public bool GetBool(int Id)
    {
        return CharacterAnimator.GetBool(Id);
    }

    public int GetIneger(int Id)
    {
        return CharacterAnimator.GetInteger(Id);
    }

    public float GetFloat(int Id)
    {
        return CharacterAnimator.GetFloat(Id);
    }
    #endregion getter/setter methods
    public int GetCurrentAnimationId()
    {
        AnimatorStateInfo stateInfo = CharacterAnimator.GetCurrentAnimatorStateInfo(0);
        return stateInfo.shortNameHash;
    }

    public void ApplyHitFreeze(int FramesToFreeze)
    {
        if (FramesToFreeze == 0) return;
        animatorState.FreezeFramesRemaining = FramesToFreeze;
        SetAnimatorState(EAnimatorState.Freeze);
    }
    // Move Actor freeze logic to BaseActor.
    public void UpdateHitFreezeLogic()
    {
        const float ShakeDistance = .1f;
        if (animatorState.FreezeFramesRemaining <= 1)
        {
            --animatorState.FreezeFramesRemaining;
            SetAnimatorState(EAnimatorState.Normal);
        }
        else if (animatorState.FreezeFramesRemaining > 1)
        {
            --animatorState.FreezeFramesRemaining;
            CharacterSprite.transform.localPosition = ((animatorState.FreezeFramesRemaining / 3) % 2 == 1 ? -1 : 1) * ShakeDistance * FVector2.Right;
        }
    }

    private void SetAnimatorState(EAnimatorState AnimatorState)
    {
        if (animatorState.CurrentAnimatorState == AnimatorState) return;

        animatorState.CurrentAnimatorState = AnimatorState;
        switch (animatorState.CurrentAnimatorState)
        {
            case EAnimatorState.Normal: SetActorTimeScale(1); CharacterSprite.transform.localPosition = Vector3.zero; return;
            case EAnimatorState.Freeze: SetActorTimeScale(0); return;
        }
    }

    private struct FPropertyState
    {
        public EPropertyType PropertyType;
        public float FloatValue;
        public int IntValue;
        public bool BoolValue;
    }
}
