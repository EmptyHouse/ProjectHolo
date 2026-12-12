using System;
using UnityEngine;

namespace EmptyHouseGames.ProjectHolo.Animation
{
    [System.Serializable]
    public class EHClipData
    {
        private enum EClipAlternatingType
        {
            None, 
            EveryTick,
            OnEnter,
        }
        
        [SerializeField] private AnimationClip[] Clips;
        [SerializeField] private string PropertyOffset;
        [SerializeField] private EClipAlternatingType AlternatingClipType;
        private int[] ClipHashIds;
        private int[] ClipTime;
        public int CurrentTime { get; set; }
        public int CurrentClipIndex { get; set; }
        private int PropertyOffsetId;
        [SerializeField] private Transition[] ExitTransitions;
        private EHTransition[] Transitions;
        private bool HasExitTime;
        private EHStateMachine StateMachine;
        // Events for each clip in Clips. A clip without its own entry uses the first clip's events
        private EHAnimClipEvent[] ClipEvents;

        public void InitializeClipData(EHStateMachine StateMachine)
        {
            EHAnimClipEvent FirstClipEvent = StateMachine.GetClipEventForClipId(Clips[0]);
            this.StateMachine = StateMachine;
            ClipHashIds = new int[Clips.Length];
            ClipTime = new int[Clips.Length];
            ClipEvents = new EHAnimClipEvent[Clips.Length];
            for (int i = 0; i < Clips.Length; ++i)
            {
                ClipTime[i] = Mathf.RoundToInt(Clips[i].length / EHTime.FixedDeltaTime);
                ClipHashIds[i] = Animator.StringToHash(Clips[i].name);
                ClipEvents[i] = StateMachine.GetClipEventForClipId(Clips[i]) ?? FirstClipEvent;
            }

            if (PropertyOffset != string.Empty)
            {
                PropertyOffsetId = Animator.StringToHash(PropertyOffset);
            }
            
            HasExitTime = !Clips[0].isLooping && ExitTransitions.Length <= 0;
            
            if (ExitTransitions.Length <= 0)
            {
                Transitions = Array.Empty<EHTransition>();
                return;
            }

            Transitions = new EHTransition[ExitTransitions.Length];
            for (int i = 0; i < ExitTransitions.Length; ++i)
            {
                Transitions[i] = new EHTransition(ExitTransitions[i], StateMachine);
            }
        }

        public void OnClipBegin()
        {
            CurrentTime = 0;
            if (PropertyOffsetId == 0) return;
            switch (AlternatingClipType)
            {
                case EClipAlternatingType.None: return;
                case EClipAlternatingType.EveryTick:
                    StateMachine.OnIntValueChangedDel += OnPropertyUpdatedEvent;
                    goto case EClipAlternatingType.OnEnter;
                case EClipAlternatingType.OnEnter:
                    UpdateCurrentIndex(StateMachine.GetInteger(PropertyOffsetId));
                    break;
            }
        }

        public void OnClipEnd()
        {
            if (AlternatingClipType == EClipAlternatingType.EveryTick)
                StateMachine.OnIntValueChangedDel -= OnPropertyUpdatedEvent;
        }

        public void TickClipTime()
        {
            EHAnimClipEvent ClipEvent = ClipEvents[CurrentClipIndex];
            if (ClipEvent != null)
            {
                int ClipLength = ClipTime[CurrentClipIndex];
                int LoopFrame = ClipLength > 0 ? CurrentTime % ClipLength : CurrentTime;
                ClipEvent.PlayEventAtFrame(CurrentTime, LoopFrame);
            }
            CurrentTime++;
        }

        public bool IsEndOfClip()
        {
            if (HasExitTime)
                return CurrentTime > ClipTime[CurrentClipIndex];
            foreach (EHTransition Transition in Transitions)
            {
                if (Transition.EvaluateExitConditions(StateMachine)) return true;
            }

            return false;
        }

        public void GetClipData(out int ClipHashId, out float ClipTime)
        {
            ClipHashId = ClipHashIds[CurrentClipIndex];
            ClipTime = (float)CurrentTime / this.ClipTime[CurrentClipIndex];
        }

        /// <summary>
        /// The current clip and frames since it started, for baked animation (see EHBakedAnimationSet.GetSampleFrame)
        /// </summary>
        public void GetClipFrame(out int ClipHashId, out int ClipFrame)
        {
            ClipHashId = ClipHashIds[CurrentClipIndex];
            ClipFrame = CurrentTime;
        }

        public void OnPropertyUpdatedEvent(int PropertyId, int PropertyIntValue)
        {
            if (PropertyId != PropertyOffsetId || AlternatingClipType != EClipAlternatingType.EveryTick) return;
            UpdateCurrentIndex(PropertyIntValue);
        }

        private void UpdateCurrentIndex(int PropertyOffsetValue)
        {
            CurrentClipIndex = EHMath.Mod(PropertyOffsetValue, Clips.Length);
        }

        public int GetClipHashIdAtIndex(int Index)
        {
            return ClipHashIds[Index];
        }
    }
}

