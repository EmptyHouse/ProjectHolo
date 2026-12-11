using EmptyHouseGames.ProjectHolo.CharacterComponent;
using EmptyHouseGames.ProjectHolo.Characters;
using EmptyHouseGames.ProjectHolo.Projectiles;

using UnityEngine;
using EmptyHouseGames.ProjectHolo.Network;

namespace EmptyHouseGames.ProjectHolo.GameplayEffects
{
    [CreateAssetMenu(fileName = "InaTentacleEffect", menuName = "GameplayEffects/InaTentacleEffects", order = 1)]
public class EHInaTentacleEffect : EHEffect
{
    [SerializeField] private EHBaseProjectile InaTentaclePrefab;
    [SerializeField] private int DefaultFrameDelay;
    [SerializeField] private int DefaultTentacleCount = 1;
    [SerializeField] private int DelayBetweenTentacles;
    [SerializeField] private float DefaultSpawnOffset;
    [SerializeField] private float OffsetBetweenTentacles;

    private class InaTentacleStateHolder : EffectStateHolder
    {
        public int CurrentTentacleCount;
        public int CurrentTimeRemaining;
        public float CachedDirection;
        public float CurrentOffset;
        public EHActor CachedInaActor;
    }

    private InaTentacleStateHolder inaTentacleStateHolder;

    private int r_CurrentTentacleCount
    {
        get => inaTentacleStateHolder.CurrentTentacleCount;
        set => inaTentacleStateHolder.CurrentTentacleCount = value;
    }

    private int r_CurrentTimeRemaining
    {
        get => inaTentacleStateHolder.CurrentTimeRemaining;
        set => inaTentacleStateHolder.CurrentTimeRemaining = value;
    }

    private float r_CachedDirection
    {
        get => inaTentacleStateHolder.CachedDirection;
        set => inaTentacleStateHolder.CachedDirection = value;
    }

    private float r_CurrentOffset
    {
        get => inaTentacleStateHolder.CurrentOffset;
        set => inaTentacleStateHolder.CurrentOffset = value;
    }

    private EHActor r_CachedInaCharacter
    {
        get => inaTentacleStateHolder.CachedInaActor;
        set => inaTentacleStateHolder.CachedInaActor = value;
    }

    protected override EffectStateHolder CreateNewEffectSaveState()
    {
        return new InaTentacleStateHolder();
    }

    protected override void Awake()
    {
        base.Awake();
        inaTentacleStateHolder = EffectSaveState as InaTentacleStateHolder;
    }

    public override void InitializeEffect(EHEffectManagerComponent EffectManagerComponent)
    {
        base.InitializeEffect(EffectManagerComponent);
        r_CachedInaCharacter = EffectManagerComponent.GetAssociatedActor();
    }

    public override void OnBeginEffect()
    {
        base.OnBeginEffect();
        r_CurrentTentacleCount = 0;
        r_CachedDirection = Mathf.Sign(r_CachedInaCharacter.r_Scale.X);
        r_CurrentOffset = r_CachedInaCharacter.r_Position.X + (r_CachedDirection * DefaultSpawnOffset);
        if (DefaultFrameDelay <= 0)
        {
            SpawnTentacleProjectile();
        }
        else
        {
            r_CurrentTimeRemaining = DefaultFrameDelay;
        }
    }

    public override void TickEffect()
    {
        base.TickEffect();
        if (r_CurrentTimeRemaining <= 0)
        {
            SpawnTentacleProjectile();
        }

        r_CurrentTimeRemaining--;
    }

    private void SpawnTentacleProjectile()
    {
        r_CurrentTentacleCount++;
        if (r_CurrentTentacleCount >= DefaultTentacleCount) r_ReadyToRemove = true;
        r_CachedInaCharacter.SpawnActor(InaTentaclePrefab, new FVector2(r_CurrentOffset, 0));
        r_CurrentOffset += (OffsetBetweenTentacles * r_CachedDirection);
        r_CurrentTimeRemaining = DelayBetweenTentacles;
    }

    #region rollback state
    protected override System.Type BinaryStateType => typeof(InaTentacleStateHolder);

    protected override void WriteStateFields(EHStateWriter Writer)
    {
        base.WriteStateFields(Writer);
        Writer.Write(inaTentacleStateHolder.CurrentTentacleCount, "CurrentTentacleCount");
        Writer.Write(inaTentacleStateHolder.CurrentTimeRemaining, "CurrentTimeRemaining");
        Writer.Write(inaTentacleStateHolder.CachedDirection, "CachedDirection");
        Writer.Write(inaTentacleStateHolder.CurrentOffset, "CurrentOffset");
        Writer.WriteRef(inaTentacleStateHolder.CachedInaActor, "CachedInaActor");
    }

    protected override void ReadStateFields(EHStateReader Reader)
    {
        base.ReadStateFields(Reader);
        inaTentacleStateHolder.CurrentTentacleCount = Reader.ReadInt();
        inaTentacleStateHolder.CurrentTimeRemaining = Reader.ReadInt();
        inaTentacleStateHolder.CachedDirection = Reader.ReadFloat();
        inaTentacleStateHolder.CurrentOffset = Reader.ReadFloat();
        inaTentacleStateHolder.CachedInaActor = Reader.ReadRef<EHActor>();
    }
    #endregion rollback state

    // Legacy holder path. Not used while UsesBinaryState is true; removed when the migration is finished
public override void LoadStateHolder(EHStateHolder ReloadState)
    {
        base.LoadStateHolder(ReloadState);
        inaTentacleStateHolder = ReloadState as InaTentacleStateHolder;
    }
}

}
