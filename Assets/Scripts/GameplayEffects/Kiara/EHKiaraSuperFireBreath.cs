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

    public override void OnBeginEffect()
    {
        base.OnBeginEffect();
        CachedKiaraActor = (EHKiara) EffectManagerComponent.GetAssociatedActor();
        PositionOfLastSpawn = CachedKiaraActor.r_Position.X;
        PositionOfLastSpawn += Mathf.Sign(CachedKiaraActor.r_Scale.X) * DefaultOffset;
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
        CachedKiaraActor.SpawnActor(FirePillarPrefab, new FVector2(PositionOfLastSpawn));
        PositionOfLastSpawn += Mathf.Sign(CachedKiaraActor.r_Scale.X) * SpacingBetweenFire;
        if (CurrentPillarCount >= FirePillarCount)
        {
            r_ReadyToRemove = true;
        }
    }
}
