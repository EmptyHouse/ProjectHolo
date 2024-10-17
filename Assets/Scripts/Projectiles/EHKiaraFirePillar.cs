
public class EHKiaraFirePillar : EHBaseProjectile
{
    public override void OnSpawned()
    {
        base.OnSpawned();
        AudioActorComponent.PlayAudioClipById("burn");
    }
}
