using EmptyHouseGames.ProjectHolo.CharacterComponent;
using EmptyHouseGames.ProjectHolo.Characters;
using EmptyHouseGames.ProjectHolo.Managers;
using EmptyHouseGames.ProjectHolo.Projectiles;
using UnityEngine;

namespace EmptyHouseGames.ProjectHolo.GameplayEffects
{
    [CreateAssetMenu(fileName = "KiaraFireBreath", menuName = "GameplayEffects/KiaraFireBreath", order = 1)]
    public class EHKiaraSuperFireBreath : EHEffect
    {
        [SerializeField] private float DefaultOffset;
        [SerializeField] private float SpacingBetweenFire;
        [SerializeField] private int FirePillarCount;
        [SerializeField] private int DelayFramesBetweenFire;
        [SerializeField] private EHCameraShakeEffect CameraShakeEffect;
        [SerializeField] private EHKiaraFirePillar FirePillarPrefab;

        private class KiaraSuperFireBreathStateHolder : EffectStateHolder
        {
            public int TotalFramesSinceLastSpawn;
            public int CurrentPillarCount;
            public float PositionOfLastSpawn;
            public float DirectionOfAttack;
            public EHKiara CachedKiara;
        }

        private KiaraSuperFireBreathStateHolder kiaraSuperStateHolder;

        private int r_TotalFramesSinceLastSpawn
        {
            get => kiaraSuperStateHolder.TotalFramesSinceLastSpawn;
            set => kiaraSuperStateHolder.TotalFramesSinceLastSpawn = value;
        }

        private int r_CurrentPillarCount
        {
            get => kiaraSuperStateHolder.CurrentPillarCount;
            set => kiaraSuperStateHolder.CurrentPillarCount = value;
        }

        private float r_PositionOfLastSpawn
        {
            get => kiaraSuperStateHolder.PositionOfLastSpawn;
            set => kiaraSuperStateHolder.PositionOfLastSpawn = value;
        }

        private float r_DirectionOfAttack
        {
            get => kiaraSuperStateHolder.DirectionOfAttack;
            set => kiaraSuperStateHolder.DirectionOfAttack = value;
        }

        private EHKiara r_CachedKiaraActor
        {
            get => kiaraSuperStateHolder.CachedKiara;
            set => kiaraSuperStateHolder.CachedKiara = value;
        }


        public override void InitializeEffect(EHEffectManagerComponent EffectManagerComponent)
        {
            base.InitializeEffect(EffectManagerComponent);
            r_CachedKiaraActor = EffectManagerComponent.GetAssociatedActor() as EHKiara;
        }

        protected override EffectStateHolder CreateNewEffectSaveState()
        {
            return new KiaraSuperFireBreathStateHolder();
        }

        protected override void Awake()
        {
            base.Awake();
            kiaraSuperStateHolder = EffectSaveState as KiaraSuperFireBreathStateHolder;
        }

        public override void OnBeginEffect()
        {
            base.OnBeginEffect();
            r_DirectionOfAttack = Mathf.Sign(r_CachedKiaraActor.r_Scale.X);
            r_PositionOfLastSpawn = r_CachedKiaraActor.r_Position.X;
            r_PositionOfLastSpawn += r_DirectionOfAttack * DefaultOffset;
            r_CurrentPillarCount = 0;
            EHLocalGameMode LocalGameMode = (EHLocalGameMode)EHGameInstance.Instance.GameMode;
            LocalGameMode.MainGameCamera.StartCameraShake(CameraShakeEffect);
            SpawnFirePillar();
        }

        public override void TickEffect()
        {
            base.TickEffect();
            r_TotalFramesSinceLastSpawn++;
            if (r_TotalFramesSinceLastSpawn >= DelayFramesBetweenFire)
            {
                SpawnFirePillar();
            }
        }

        private void SpawnFirePillar()
        {
            r_CurrentPillarCount++;
            r_TotalFramesSinceLastSpawn = 0;
            EHKiaraFirePillar Pillar = r_CachedKiaraActor.SpawnActor(FirePillarPrefab, new FVector2(r_PositionOfLastSpawn));
            Pillar.r_Scale = new FVector2(r_DirectionOfAttack * Mathf.Abs(Pillar.r_Scale.X), Pillar.r_Scale.Y);
            r_PositionOfLastSpawn += r_DirectionOfAttack * SpacingBetweenFire;
            if (r_CurrentPillarCount >= FirePillarCount)
            {
                r_ReadyToRemove = true;
            }
        }

        public override void LoadStateHolder(EHStateHolder ReloadState)
        {
            base.LoadStateHolder(ReloadState);
            kiaraSuperStateHolder = ReloadState as KiaraSuperFireBreathStateHolder;
        }
    }
}