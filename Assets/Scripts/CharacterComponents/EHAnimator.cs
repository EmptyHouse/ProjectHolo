using System;
using System.Collections.Generic;
using UnityEngine;


namespace EmptyHouseGames.ProjectHolo.CharacterComponent
{
    public enum EDrawLayer
    {
        Default, // Anything in the default layer will be drawn under the main characters
        TopCharacter,
        BottomCharacter,
    }


    /// <summary>
    /// Essentially acts as a wrapper to the unity standard controller, but allows for determinism, by saving the
    /// normalized time of the animation every frame. Also adds functionality to buffer triggers. If you set a trigger you can
    /// also pass in the number of frames to buffer
    /// </summary>
    [Obsolete("Please Use EHStateMachine instead")]
    public class EHAnimator : EHActorComponent, ITickable, ISerializable
    {
        private static readonly int Anim_MotionTime = Animator.StringToHash("MotionTime");
        #region const values
        private const int DefaultLayer = 8;
        private const int Character1Layer = 6;
        private const int Character2Layer = 7;
        #endregion const values
    
        [System.Serializable]
        private class EHCharacterAnimatorState : EHStateHolder
        {
            public float MotionTime;
            public float MotionTimeStep;
            public int AnimationClipID;
            public EDrawLayer DrawLayer;

            public List<FAnimatorPropertyState> AnimatorPropertyStateList;
            public LinkedList<EHBufferedInput> BufferedButtonInputs;
        }
    
        [System.Serializable]
        protected class EHBufferedInput
        {
            public int AnimationId;
            public int BufferEndFrame;
        }

        [Header("Debug Values")]
        [SerializeField]
        private bool DebugAnimator = false;

        private EDrawLayer DrawLayer
        {
            get => animatorState.DrawLayer;
            set
            {
                animatorState.DrawLayer = value;
                CharacterSprite.gameObject.layer = DrawLayerToLayer(value);
            }
        }

        private EHCharacterAnimatorState animatorState = new EHCharacterAnimatorState();

        private Animator CharacterAnimator;
        private SpriteRenderer CharacterSprite;

        private LinkedList<EHBufferedInput> BufferedButtonInputs = new LinkedList<EHBufferedInput>();

        public float MotionTime
        {
            get => animatorState.MotionTime;
            private set => animatorState.MotionTime = value;
        }

        #region monobehaviour methods
        protected override void Awake()
        {
            base.Awake();
            CharacterAnimator = GetComponent<Animator>();
            CharacterSprite = GetComponentInChildren<SpriteRenderer>();
            CharacterAnimator.enabled = DebugAnimator;
        
        }
        #endregion monobehaviour methods

        #region override methods
        public void Tick()
        {
            if (ActorDeltaTime > 0f)
            {
                SetFloat(Anim_MotionTime, MotionTime += animatorState.MotionTimeStep);
                if (!DebugAnimator)
                {
                    CharacterAnimator.Update(ActorDeltaTime);
                }
                AnimatorStateInfo stateInfo = CharacterAnimator.GetCurrentAnimatorStateInfo(0);
                if (animatorState.AnimationClipID != stateInfo.fullPathHash)
                {
                    animatorState.AnimationClipID = stateInfo.fullPathHash;
                    MotionTime = 0;
                    animatorState.MotionTimeStep = EHTime.FixedDeltaTime / stateInfo.length;
                    SetFloat(Anim_MotionTime, MotionTime);
                    CharacterAnimator.Update(0);
                }
            }
            EHDebugUI.Instance.PrintMessage("MotionTime: " + MotionTime.ToString("0.000"));
            UpdateTriggerBuffers();
        }

        MonoBehaviour ITickable.BaseBehaviour => this;
    
        // Might require a refactor later, but should be fine for now while there's not a lot going on in the game
        public EHStateHolder SaveStateHolder()
        {
            AnimatorStateInfo stateInfo = CharacterAnimator.GetCurrentAnimatorStateInfo(0);
            List<FAnimatorPropertyState> AnimPropertyStateList = new List<FAnimatorPropertyState>();
        
            animatorState.AnimationClipID = stateInfo.fullPathHash;
            animatorState.MotionTime = MotionTime;
            foreach (AnimatorControllerParameter parameter in CharacterAnimator.parameters)
            {
                switch (parameter.type)
                {
                    case AnimatorControllerParameterType.Bool:
                        AnimPropertyStateList.Add(new FAnimatorPropertyState()
                        {
                            PropertyType = parameter.type,
                            AnimPropertyHash = parameter.nameHash,
                            BoolValue = CharacterAnimator.GetBool(parameter.nameHash),

                        });
                        break;
                    case AnimatorControllerParameterType.Trigger:
                        AnimPropertyStateList.Add(new FAnimatorPropertyState()
                        {
                            PropertyType = parameter.type,
                            AnimPropertyHash = parameter.nameHash,
                            BoolValue = CharacterAnimator.GetBool(parameter.nameHash),

                        });
                        break;
                    case AnimatorControllerParameterType.Int:
                        AnimPropertyStateList.Add(new FAnimatorPropertyState()
                        {
                            PropertyType = parameter.type,
                            AnimPropertyHash = parameter.nameHash,
                            IntValue = CharacterAnimator.GetInteger(parameter.nameHash),

                        });
                        break;
                    case AnimatorControllerParameterType.Float:
                        AnimPropertyStateList.Add(new FAnimatorPropertyState()
                        {
                            PropertyType = parameter.type,
                            AnimPropertyHash = parameter.nameHash,
                            FloatValue = CharacterAnimator.GetFloat(parameter.nameHash),

                        });
                        break;
                }
            }
            animatorState.AnimatorPropertyStateList = AnimPropertyStateList;
            animatorState.BufferedButtonInputs = new LinkedList<EHBufferedInput>(BufferedButtonInputs);
            return animatorState;
        }

        public void LoadStateHolder(EHStateHolder ReloadedState)
        {
            if (ReloadedState == null)
            {
                return;
            }
            animatorState = (EHCharacterAnimatorState) ReloadedState;
            DrawLayer = animatorState.DrawLayer;// We need to directly set it so that it applies to our gameObject
            CharacterAnimator.Play(animatorState.AnimationClipID, 0, 0);
            CharacterAnimator.SetFloat(Anim_MotionTime, animatorState.MotionTime);
            CharacterAnimator.Update(0);
            foreach (FAnimatorPropertyState AnimPropertyState in animatorState.AnimatorPropertyStateList)
            {
                switch (AnimPropertyState.PropertyType)
                {
                    case AnimatorControllerParameterType.Bool:
                    case AnimatorControllerParameterType.Trigger:
                        CharacterAnimator.SetBool(AnimPropertyState.AnimPropertyHash, AnimPropertyState.BoolValue);
                        break;
                    case AnimatorControllerParameterType.Int:
                        CharacterAnimator.SetInteger(AnimPropertyState.AnimPropertyHash, AnimPropertyState.IntValue);
                        break;
                    case AnimatorControllerParameterType.Float:
                        CharacterAnimator.SetFloat(AnimPropertyState.AnimPropertyHash, AnimPropertyState.FloatValue);
                        break;
                }
            }
            BufferedButtonInputs = animatorState.BufferedButtonInputs;
        }
        #endregion override methods

        #region getter/setter methods
        public void SetDrawOrder(EDrawLayer DrawLayer)
        {
            this.DrawLayer = DrawLayer;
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

        public int GetInteger(int Id)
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

        public void GetCurrentAnimationStateInfo(out AnimatorStateInfo StateInfo)
        {
            StateInfo = CharacterAnimator.GetCurrentAnimatorStateInfo(0);
        }

        // Updates the animator without advancing time. Good to show a new animation state without progressing in the animator
        public void UpdateAnimatorZeroTime()
        {
            CharacterAnimator.Update(0);
        }

        public void ResetToIdle()
        {
            CharacterAnimator.SetTrigger("Reset");
        }
    
        #region buffered trigger methods

        public void StartTriggerBuffer(int AnimationHash, int FramesToBuffer = 0)
        {
            SetTrigger(AnimationHash);
            if (FramesToBuffer <= 0) return;
        
            LinkedListNode<EHBufferedInput> CurrentNode = BufferedButtonInputs.First;
            // We will remove from our buffered input list if it is already being buffered
            while (CurrentNode != null)
            {
                if (CurrentNode.Value.AnimationId == AnimationHash)
                {
                    CurrentNode.Value.BufferEndFrame = FramesToBuffer;
                    return;
                }
                CurrentNode = CurrentNode.Next;
            }
            //Add our Buffered input to our buffer list
            BufferedButtonInputs.AddLast(new EHBufferedInput()
            {
                AnimationId = AnimationHash,
                BufferEndFrame = FramesToBuffer,
            });
        }

        public void PlayClip(AnimationClip Clip)
        {
            CharacterAnimator.Play(Clip.name);
        }

        public void PlayClipByHash(int AnimationHash)
        {
            CharacterAnimator.Play(AnimationHash);
        }

        private void UpdateTriggerBuffers()
        {
            LinkedListNode<EHBufferedInput> CurrentNode = BufferedButtonInputs.First;
            while (CurrentNode != null)
            {
                if (CurrentNode.Value.BufferEndFrame-- <= 0)
                {
                    ResetTrigger(CurrentNode.Value.AnimationId);
                    if (CurrentNode.Next != null)
                    {
                        CurrentNode = CurrentNode.Next;
                        BufferedButtonInputs.Remove(CurrentNode.Previous);
                    }
                    else
                    {
                        BufferedButtonInputs.Remove(CurrentNode);
                        CurrentNode = null;
                    }
                }
                else
                {
                    CurrentNode = CurrentNode.Next;
                }
            }
        }

        private int DrawLayerToLayer(EDrawLayer DrawLayer)
        {
            switch (DrawLayer)
            {
                case EDrawLayer.Default: return DefaultLayer;
                case EDrawLayer.TopCharacter: return Character1Layer;
                case EDrawLayer.BottomCharacter: return Character2Layer;
            }
            return 0;
        }
        #endregion buffered trigger methods
        private struct FAnimatorPropertyState
        {
            public AnimatorControllerParameterType PropertyType;
            public int AnimPropertyHash;
            public float FloatValue;
            public int IntValue;
            public bool BoolValue;
        }
    }
}