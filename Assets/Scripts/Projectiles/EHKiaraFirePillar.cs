using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class EHKiaraFirePillar : EHBaseProjectile
{
    public override void OnSpawned()
    {
        base.OnSpawned();
        AudioActorComponent.PlayAudioClipById("burn");
    }
}
