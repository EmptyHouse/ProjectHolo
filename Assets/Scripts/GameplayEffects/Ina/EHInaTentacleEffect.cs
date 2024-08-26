using System.Collections;
using System.Collections.Generic;
using EmptyHouseGames.ProjectHolo;
using UnityEngine;

[CreateAssetMenu(fileName = "InaTentacleEffect", menuName = "GameplayEffects/InaTentacleEffects", order = 1)]
public class EHInaTentacleEffect : EHEffect
{
    [SerializeField] private EHBaseProjectile InaTentaclePrefab;
    [SerializeField] private int DefaultFrameDelay;
    [SerializeField] private int DefaultTentacleCount = 1;
    [SerializeField] private int DelayBetweenTentacles;
    [SerializeField] private float DefaultSpawnOffset;
    [SerializeField] private float OffsetBetweenTentacles;

    private int CurrentTentacleCount;
    private int CurrentTimeRemaining;
    private float CachedDirection;
    private float CurrentOffset;
    private EHActor CachedInaCharacter;

    public override void OnBeginEffect()
    {
        base.OnBeginEffect();
        CachedInaCharacter = EffectManagerComponent.GetAssociatedActor();
        CachedDirection = Mathf.Sign(CachedInaCharacter.r_Scale.X);
        CurrentOffset = CachedInaCharacter.r_Position.X + (CachedDirection * DefaultSpawnOffset);
        if (DefaultFrameDelay <= 0)
        {
            SpawnTentacleProjectile();
        }
        else
        {
            CurrentTimeRemaining = DefaultFrameDelay;
        }
    }

    public override void TickEffect()
    {
        base.TickEffect();
        if (CurrentTimeRemaining <= 0)
        {
            SpawnTentacleProjectile();
        }

        CurrentTimeRemaining--;
    }

    private void SpawnTentacleProjectile()
    {
        CurrentTentacleCount++;
        if (CurrentTentacleCount >= DefaultTentacleCount) r_ReadyToRemove = true;
        CachedInaCharacter.SpawnActor(InaTentaclePrefab, new FVector2(CurrentOffset, 0));
        CurrentOffset += (OffsetBetweenTentacles * CachedDirection);
        CurrentTimeRemaining = DelayBetweenTentacles;
    }
}
