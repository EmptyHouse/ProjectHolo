using EmptyHouseGames.ProjectHolo.GameplayEffects;
using EmptyHouseGames.ProjectHolo.Managers;
using EmptyHouseGames.ProjectHolo.PlayerState;
using EmptyHouseGames.ProjectHolo.Projectiles;

using UnityEngine;
using EmptyHouseGames.ProjectHolo.Network;

namespace EmptyHouseGames.ProjectHolo.Characters
{
    public class EHNinomaeIna : EHPlayableCharacter
    {
        private class InaStateHolder : PlayableCharacterStateHolder
        {
            public EHInaPortal[] Portals;
            public EHTako[] Takos;
            public int CurrentTakoIndex;
            public int CurrentPortalIndex;
        }
        
        [SerializeField] private int MaxPortals = 2;
        [SerializeField] private int MaxTakos = 2;
        [SerializeField] private EHInaTentacleEffect LightTentacleEffect;
        [SerializeField] private EHInaTentacleEffect MedTentacleEffect;
        [SerializeField] private EHInaTentacleEffect EXTentacleEffect;
        [SerializeField] private EHEffect SuperAttackEffect;
        private InaStateHolder inaStateHolder;

        private EHInaPortal[] r_Portals;

        private EHTako[] r_Takos;

        private int r_CurrentTakoIndex
        {
            get => inaStateHolder.CurrentTakoIndex;
            set => inaStateHolder.CurrentTakoIndex = value;
        }

        private int r_CurrentPortalIndex
        {
            get => inaStateHolder.CurrentPortalIndex;
            set => inaStateHolder.CurrentPortalIndex = value;
        }

        protected override void Awake()
        {
            base.Awake();
            inaStateHolder = actorStateHolder as InaStateHolder;
            
            r_Portals = new EHInaPortal[MaxPortals];
            r_Takos = new EHTako[MaxTakos];
        }

        protected override SceneComponentState InitializeActorStateHolder()
        {
            return new InaStateHolder();
        }

        public void OnInaStartSpecialAttack()
        {
            EffectManagerComponent.RemoveEffectByType(EEffectType.Dash);
            ActorPhysics.r_Velocity = FVector2.Zero;
        }
        

        public void AddTako(EHTako Tako)
        {
            if (r_Takos[r_CurrentTakoIndex] != null)
            {
                RemoveTako(r_Takos[r_CurrentTakoIndex]);
            }

            r_Takos[r_CurrentTakoIndex++] = Tako;
            r_CurrentTakoIndex %= r_Takos.Length;
        }

        public void RemoveTako(EHTako Tako)
        {
            if (!Tako) return;
            for (int i = 0; i < r_Takos.Length; ++i)
            {
                if (r_Takos[i] == Tako)
                {
                    r_CurrentTakoIndex = i;
                    r_Takos[i].SetReadyToAttack();
                    r_Takos[i] = null;
                    return;
                }
            }
        }

        public void AddPortal(EHInaPortal Portal)
        {
            if (r_Portals[r_CurrentPortalIndex] != null)
            {
                RemovePortal(r_Portals[r_CurrentPortalIndex]);
            }

            r_Portals[r_CurrentPortalIndex++] = Portal;
            r_CurrentPortalIndex %= r_Portals.Length;
        }

        public void RemovePortal(EHInaPortal Portal)
        {
            if (!Portal) return;
            for (int i = 0; i < r_Portals.Length; ++i)
            {
                if (r_Portals[i] == Portal)
                {
                    r_CurrentPortalIndex = i;
                    r_Portals[i].BeginDestroyPortal();
                    r_Portals[i] = null;
                    return;
                }
            }
        }

        public void OnExplodeAllPortals()
        {
            for (int i = 0; i < r_Portals.Length; ++i)
            {
                r_Portals[i]?.BeginExplodePortal();
                r_Portals[i] = null;
            }
            r_CurrentPortalIndex = 0;
        }

        public void OnBeginInaSuper()
        {
            EHPlayerState PlayerState = CharacterController.PlayerState;
            if (PlayerState)
            {
                {
                    if (!PlayerState.AttemptUseMeter(2))
                    {
                        Debug.LogWarning("Not Enough Meter to consume. How did you make it here");
                        return;
                    }
                }
            }

            EHEffect SuperAttack = EHGameInstance.Instance.SpawnPoolManager.SpawnEffect(SuperAttackEffect);
            EffectManagerComponent.ApplyEffect(SuperAttack);
            ActorPhysics.r_Velocity = FVector2.Zero;
        }

        public void OnInaTentacleAttackLight()
        {
            EHEffect TentacleAttack = EHGameInstance.Instance.SpawnPoolManager.SpawnEffect(LightTentacleEffect);
            EffectManagerComponent.ApplyEffect(TentacleAttack);
        }

        public void OnInaTentacleAttackMedium()
        {
            EHEffect TentacleAttack = EHGameInstance.Instance.SpawnPoolManager.SpawnEffect(MedTentacleEffect);
            EffectManagerComponent.ApplyEffect(TentacleAttack);
        }

        public void OnInaTentacleAttackEX()
        {
            EHEffect TentacleAttack = EHGameInstance.Instance.SpawnPoolManager.SpawnEffect(EXTentacleEffect);
            EffectManagerComponent.ApplyEffect(TentacleAttack);
        }

        #region rollback state
        protected override System.Type BinaryStateType => typeof(InaStateHolder);

        protected override void WriteStateFields(EHStateWriter Writer)
        {
            base.WriteStateFields(Writer);
            // Portals and takos are saved by SimId and restored into the same arrays, so nothing is allocated and
            // the saved state is never shared with the live arrays
            Writer.WriteRefArray(r_Portals, "Portals");
            Writer.WriteRefArray(r_Takos, "Takos");
            Writer.Write(inaStateHolder.CurrentTakoIndex, "CurrentTakoIndex");
            Writer.Write(inaStateHolder.CurrentPortalIndex, "CurrentPortalIndex");
        }

        protected override void ReadStateFields(EHStateReader Reader)
        {
            base.ReadStateFields(Reader);
            Reader.ReadRefArrayInPlace(r_Portals);
            Reader.ReadRefArrayInPlace(r_Takos);
            inaStateHolder.CurrentTakoIndex = Reader.ReadInt();
            inaStateHolder.CurrentPortalIndex = Reader.ReadInt();
        }
        #endregion rollback state

        // Legacy holder path. Not used while UsesBinaryState is true; removed when the migration is finished
        public override EHStateHolder SaveStateHolder()
        {
            inaStateHolder.Portals = new EHInaPortal[MaxPortals];
            inaStateHolder.Takos = new EHTako[MaxTakos];
            for (int i = 0; i < r_Portals.Length; ++i)
            {
                inaStateHolder.Portals[i] = r_Portals[i];
            }

            for (int i = 0; i < r_Takos.Length; ++i)
            {
                inaStateHolder.Takos[i] = r_Takos[i];
            }
            return base.SaveStateHolder();
        }

        public override void LoadStateHolder(EHStateHolder ReloadedState)
        {
            base.LoadStateHolder(ReloadedState);
            // Point at the loaded state BEFORE reading from it, and copy the arrays so adding/removing portals and
            // takos never writes into the saved state we loaded from
            inaStateHolder = ReloadedState as InaStateHolder;
            r_Portals = (EHInaPortal[])inaStateHolder.Portals.Clone();
            r_Takos = (EHTako[])inaStateHolder.Takos.Clone();
        }
    }
}

