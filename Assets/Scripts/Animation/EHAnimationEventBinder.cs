using System;
using System.Collections.Generic;
using System.Reflection;
using EmptyHouseGames.ProjectHolo.Managers;
using UnityEngine;

namespace EmptyHouseGames.ProjectHolo.Animation
{
    /// <summary>
    /// One baked animation event bound to one receiving component, ready to call
    /// </summary>
    public struct FBoundAnimationEvent
    {
        public int Frame;
        public bool RepeatOnLoop;
        // The method has [EHCosmeticEvent]: skipped while re-simulating a rollback
        public bool IsCosmetic;
        public Action Invoke;
    }

    /// <summary>
    /// Turns baked animation events (EHBakedAnimationSet.Events) into delegates on the actor's components, once, so
    /// firing one is a plain call. Follows Unity's animation event rules: every MonoBehaviour on the actor's GameObject
    /// that has a method with the event's name receives it, if that method takes nothing or one int, float, string,
    /// enum, UnityEngine.Object or AnimationEvent. The editor baker uses the same lookup to report events nobody receives
    /// </summary>
    public static class EHAnimationEventBinder
    {
        public static readonly FBoundAnimationEvent[] NoEvents = Array.Empty<FBoundAnimationEvent>();

        public struct FReceiver
        {
            public MonoBehaviour Component;
            public MethodInfo Method;
        }

        /// <summary>
        /// Binds every event of every clip in the set. Index i of the result holds the events of Set.Clips[i]
        /// </summary>
        public static FBoundAnimationEvent[][] BindAll(EHBakedAnimationSet Set, GameObject Actor)
        {
            FBoundAnimationEvent[][] Result = new FBoundAnimationEvent[Set.Clips.Length][];
            if (Set.Events == null || Set.Events.Length == 0)
            {
                for (int i = 0; i < Result.Length; ++i) Result[i] = NoEvents;
                return Result;
            }

            MonoBehaviour[] Components = Actor.GetComponents<MonoBehaviour>();
            List<FBoundAnimationEvent> Bound = new List<FBoundAnimationEvent>();
            List<FReceiver> Receivers = new List<FReceiver>();
            for (int ClipIndex = 0; ClipIndex < Set.Clips.Length; ++ClipIndex)
            {
                FBakedClip Clip = Set.Clips[ClipIndex];
                Bound.Clear();
                for (int e = Clip.FirstEvent; e < Clip.FirstEvent + Clip.EventCount; ++e)
                {
                    FBakedEvent Event = Set.Events[e];
                    FindReceivers(Components, Event, Receivers, out string Problem);
                    if (Receivers.Count == 0)
                    {
                        Debug.LogError($"{Actor.name}: animation event {Event.FunctionName} on clip {Clip.StateName} frame " +
                                       $"{Event.Frame} is not received by any component ({Problem}). Fix the event on the clip " +
                                       "and rebake", Actor);
                        continue;
                    }
                    foreach (FReceiver Receiver in Receivers)
                    {
                        Bound.Add(new FBoundAnimationEvent
                        {
                            Frame = Event.Frame,
                            RepeatOnLoop = Event.RepeatOnLoop,
                            IsCosmetic = IsCosmetic(Receiver.Method),
                            Invoke = CreateInvoker(Receiver, Event),
                        });
                    }
                }
                Result[ClipIndex] = Bound.Count > 0 ? Bound.ToArray() : NoEvents;
            }
            return Result;
        }

        /// <summary>
        /// Calls the events due on this frame of the clip
        /// </summary>
        /// <param name="Frame">Frames since the clip started</param>
        /// <param name="LoopFrame">Frame within the current loop (same as Frame for clips that don't loop)</param>
        public static void Play(FBoundAnimationEvent[] Events, int Frame, int LoopFrame)
        {
            if (Events.Length == 0) return;
            bool IsResimulating = EHLocalGameMode.IsResimulatingFrame;
            for (int i = 0; i < Events.Length; ++i)
            {
                ref readonly FBoundAnimationEvent Event = ref Events[i];
                if (Event.Frame != (Event.RepeatOnLoop ? LoopFrame : Frame)) continue;
                if (Event.IsCosmetic && IsResimulating) continue;
                Event.Invoke();
            }
        }

        public static bool IsCosmetic(MethodInfo Method)
        {
            return Method.IsDefined(typeof(EHCosmeticEventAttribute), true);
        }

        /// <summary>
        /// Every component that receives the event. Problem says why there are none
        /// </summary>
        public static void FindReceivers(MonoBehaviour[] Components, in FBakedEvent Event, List<FReceiver> Receivers, out string Problem)
        {
            Receivers.Clear();
            Problem = "no component on the actor has a method with this name";
            if (string.IsNullOrEmpty(Event.FunctionName))
            {
                Problem = "the event has no function name";
                return;
            }
            foreach (MonoBehaviour Component in Components)
            {
                if (!Component) continue;
                MethodInfo Method = FindMethod(Component.GetType(), Event.FunctionName, out bool NameFound);
                if (Method != null)
                {
                    Receivers.Add(new FReceiver { Component = Component, Method = Method });
                }
                else if (NameFound)
                {
                    Problem = $"{Component.GetType().Name}.{Event.FunctionName} takes parameters an animation event can't " +
                              "pass (allowed: none, or one int, float, string, enum, Object or AnimationEvent)";
                }
            }
        }

        /// <summary>
        /// The most derived method with this name that an animation event can call, public or not
        /// </summary>
        private static MethodInfo FindMethod(Type ComponentType, string Name, out bool NameFound)
        {
            NameFound = false;
            const BindingFlags Flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;
            for (Type Current = ComponentType; Current != null && Current != typeof(MonoBehaviour); Current = Current.BaseType)
            {
                foreach (MethodInfo Method in Current.GetMethods(Flags))
                {
                    if (Method.Name != Name) continue;
                    NameFound = true;
                    if (IsSupported(Method)) return Method;
                }
            }
            return null;
        }

        private static bool IsSupported(MethodInfo Method)
        {
            ParameterInfo[] Parameters = Method.GetParameters();
            if (Parameters.Length == 0) return true;
            if (Parameters.Length > 1 || Method.ContainsGenericParameters) return false;
            Type Type = Parameters[0].ParameterType;
            return Type == typeof(int) || Type == typeof(float) || Type == typeof(string) || Type.IsEnum ||
                   Type == typeof(AnimationEvent) || typeof(UnityEngine.Object).IsAssignableFrom(Type);
        }

        private static Action CreateInvoker(FReceiver Receiver, FBakedEvent Event)
        {
            MonoBehaviour Target = Receiver.Component;
            MethodInfo Method = Receiver.Method;
            ParameterInfo[] Parameters = Method.GetParameters();
            if (Parameters.Length == 0)
            {
                return (Action)Delegate.CreateDelegate(typeof(Action), Target, Method);
            }

            Type Type = Parameters[0].ParameterType;
            if (Type == typeof(int))
            {
                Action<int> Call = (Action<int>)Delegate.CreateDelegate(typeof(Action<int>), Target, Method);
                int Value = Event.IntParameter;
                return () => Call(Value);
            }
            if (Type == typeof(float))
            {
                Action<float> Call = (Action<float>)Delegate.CreateDelegate(typeof(Action<float>), Target, Method);
                float Value = Event.FloatParameter;
                return () => Call(Value);
            }
            if (Type == typeof(string))
            {
                Action<string> Call = (Action<string>)Delegate.CreateDelegate(typeof(Action<string>), Target, Method);
                string Value = Event.StringParameter;
                return () => Call(Value);
            }

            // Enums, Objects and AnimationEvent: rare, so a reflection call is fine. The argument is built once
            object Argument;
            if (Type.IsEnum)
            {
                Argument = Enum.ToObject(Type, Event.IntParameter);
            }
            else if (Type == typeof(AnimationEvent))
            {
                Argument = new AnimationEvent
                {
                    functionName = Event.FunctionName,
                    intParameter = Event.IntParameter,
                    floatParameter = Event.FloatParameter,
                    stringParameter = Event.StringParameter,
                    objectReferenceParameter = Event.ObjectParameter,
                };
            }
            else
            {
                // Unity passes null when the object doesn't fit the parameter
                Argument = Event.ObjectParameter && Type.IsInstanceOfType(Event.ObjectParameter) ? Event.ObjectParameter : null;
            }
            object[] Arguments = { Argument };
            return () => Method.Invoke(Target, Arguments);
        }
    }
}
