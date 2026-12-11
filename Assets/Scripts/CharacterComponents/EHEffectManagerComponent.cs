using System.Collections.Generic;
using EmptyHouseGames.ProjectHolo.GameplayEffects;
using EmptyHouseGames.ProjectHolo.Managers;
using UnityEngine;
using EmptyHouseGames.ProjectHolo.Network;
using UnityEngine.Events;

namespace EmptyHouseGames.ProjectHolo.CharacterComponent
{
    public class EHEffectManagerComponent : EHActorComponent, ITickable, ISerializable, IRollbackState
    {
        private class EffectManagerStateHolder : EHStateHolder
        {
            public UnityAction<EEffectType> OnEffectAdded;
            public UnityAction<EEffectType> OnEffectRemoved;
            public List<EHEffect> ActiveEffects;
        }

        private EffectManagerStateHolder effectManagerStateHolder;
    
        public UnityAction<EEffectType> r_OnEffectAdded;
        public UnityAction<EEffectType> r_OnEffectRemoved;
        private List<EHEffect> r_ActiveEffects = new List<EHEffect>();

        protected override void Awake()
        {
            base.Awake();
            effectManagerStateHolder = new EffectManagerStateHolder();
        }

        public void ApplyEffect(EHEffect Effect)
        {
            Effect.InitializeEffect(this);
            if (r_ActiveEffects.Count > 0)
            {
                for (int i = r_ActiveEffects.Count - 1; i >= 0; --i)
                {
                    EHEffect OtherEffect = r_ActiveEffects[i];
                    if (Effect.IsEffectSameType(OtherEffect))
                    {
                        switch (Effect.StackType)
                        {
                            case EStackType.Multiple:
                            
                                break;
                            case EStackType.SingleCount:
                                // If an effect of the same type is found we will replace it with the new effect
                                RemoveEffect(OtherEffect, true);
                                break;
                            case EStackType.Stackable:
                                // If an effect of the same type is found we will increment the stack count
                                ((EHStackableEffect)OtherEffect).IncrementStack();
                                return;
                        }
                    }
                }
            }
            Effect.OnBeginEffect();
            AddEffect(Effect);
        }

        private void AddEffect(EHEffect Effect)
        {
            r_ActiveEffects.Add(Effect);
            r_OnEffectAdded?.Invoke(Effect.EffectType);
        }

        public void RemoveAllEffects()
        {
            foreach (EHEffect Effect in r_ActiveEffects)
            {
                Effect.OnEndEffect();
                EHGameInstance.Instance.SpawnPoolManager.DespawnEffect(Effect);
            }
            r_ActiveEffects.Clear();
        }

        public void RemoveEffect(EHEffect Effect, bool IgnoreEndEffect = false)
        {
            if (r_ActiveEffects.Contains(Effect))
            {
                Effect.OnEndEffect();
                r_ActiveEffects.Remove(Effect);
                EHGameInstance.Instance.SpawnPoolManager.DespawnEffect(Effect);
            }
            if (!IgnoreEndEffect)
            {
                r_OnEffectRemoved?.Invoke(Effect.EffectType);
            }
        }

        public void RemoveEffectByType(EEffectType EffectType)
        {
            EHEffect EffectToRemove = null;
            foreach (EHEffect Effect in r_ActiveEffects)
            {
                if (Effect.EffectType == EffectType)
                {
                    EffectToRemove = Effect;
                    break;
                }
            }

            if (EffectToRemove != null)
            {
                RemoveEffect(EffectToRemove);
            }
        }

        public bool ContainsEffectOfType(EEffectType EffectType)
        {
            foreach (EHEffect Effect in r_ActiveEffects)
            {
                if (Effect.EffectType == EffectType) return true;
            }

            return false;
        }

        #region override methods
        public void Tick()
        {
            for (int i = r_ActiveEffects.Count - 1; i >= 0; --i)
            {
                EHEffect Effect = r_ActiveEffects[i];
                if (Effect.r_ReadyToRemove)
                {
                    RemoveEffect(Effect);
                    continue;
                }
                Effect.TickEffect();
            }
        }

        public MonoBehaviour BaseBehaviour => this;

        public EHEffect GetFirstEffectOfType(EEffectType EffectType)
        {
            foreach (EHEffect Effect in r_ActiveEffects)
            {
                if (Effect.EffectType == EffectType)
                {
                    return Effect;
                }
            }

            return null;
        }
        #endregion override methods

        public bool UsesBinaryState => true;

        public void WriteState(EHStateWriter Writer)
        {
            Writer.WriteRefList(r_ActiveEffects, "ActiveEffects");
            // The dash and combo effects subscribe to these during a match
            Writer.WriteEvent(r_OnEffectAdded, "OnEffectAdded");
            Writer.WriteEvent(r_OnEffectRemoved, "OnEffectRemoved");
        }

        public void ReadState(EHStateReader Reader)
        {
            Reader.ReadRefListInto(r_ActiveEffects);
            r_OnEffectAdded = Reader.ReadEvent<UnityAction<EEffectType>>();
            r_OnEffectRemoved = Reader.ReadEvent<UnityAction<EEffectType>>();
        }

        // Legacy holder path. Not used while UsesBinaryState is true; removed when the migration is finished
        public EHStateHolder SaveStateHolder()
        {
            effectManagerStateHolder.OnEffectAdded = r_OnEffectAdded;
            effectManagerStateHolder.OnEffectRemoved = r_OnEffectRemoved;
            effectManagerStateHolder.ActiveEffects = new List<EHEffect>(r_ActiveEffects);
            return effectManagerStateHolder;
        }

        public void LoadStateHolder(EHStateHolder ReloadState)
        {
            effectManagerStateHolder = ReloadState as EffectManagerStateHolder;
            r_OnEffectAdded = effectManagerStateHolder.OnEffectAdded;
            r_OnEffectRemoved = effectManagerStateHolder.OnEffectRemoved;
            // Copy so that adding/removing effects never changes the saved state we loaded from
            r_ActiveEffects = new List<EHEffect>(effectManagerStateHolder.ActiveEffects);
        }
    }
}