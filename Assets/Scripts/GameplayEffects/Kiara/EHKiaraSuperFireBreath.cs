using System.Collections;
using System.Collections.Generic;
using EmptyHouseGames.ProjectHolo;
using UnityEngine;

[CreateAssetMenu(fileName = "KiaraFireBreath", menuName = "GameplayEffects/KiaraFireBreath", order = 1)]
public class EHKiaraSuperFireBreath : EHEffect
{
    [SerializeField] private float DefaultOffset;
    [SerializeField] private float SpacingBetweenFire;
    [SerializeField] private int FirePillarCount;
    [SerializeField] private int DelayFramesBetweenFire;
    [SerializeField] private EHCameraShakeEffect CameraShakeEffect;
    [SerializeField] private EHKiaraFirePillar FirePillarPrefab;
    private int TotalFramesSinceLastSpawn;
    private int CurrentPillarCount;
    private EHKiara CachedKiaraActor;
    private float PositionOfLastSpawn;
    private float DirectionOfAttack;

    public override void OnBeginEffect()
    {
        base.OnBeginEffect();
        CachedKiaraActor = (EHKiara) EffectManagerComponent.GetAssociatedActor();
        DirectionOfAttack = Mathf.Sign(CachedKiaraActor.r_Scale.X);
        PositionOfLastSpawn = CachedKiaraActor.r_Position.X;
        PositionOfLastSpawn += DirectionOfAttack * DefaultOffset;
        CurrentPillarCount = 0;
        EHLocalGameMode LocalGameMode = (EHLocalGameMode)EHGameInstance.Instance.GameMode;
        LocalGameMode.MainGameCamera.StartCameraShake(CameraShakeEffect);
        SpawnFirePillar();
    }

    public override void TickEffect()
    {
        base.TickEffect();
        TotalFramesSinceLastSpawn++;
        if (TotalFramesSinceLastSpawn >= DelayFramesBetweenFire)
        {
            SpawnFirePillar();
        }
    }

    private void SpawnFirePillar()
    {
        CurrentPillarCount++;
        TotalFramesSinceLastSpawn = 0;
        EHKiaraFirePillar Pillar = CachedKiaraActor.SpawnActor(FirePillarPrefab, new FVector2(PositionOfLastSpawn));
        Pillar.r_Scale = new FVector2(DirectionOfAttack * Mathf.Abs(Pillar.r_Scale.X), Pillar.r_Scale.Y);
        PositionOfLastSpawn += DirectionOfAttack * SpacingBetweenFire;
        if (CurrentPillarCount >= FirePillarCount)
        {
            r_ReadyToRemove = true;
        }
    }
}
