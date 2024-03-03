using System.Collections;
using System.Collections.Generic;
using EmptyHouseGames.ProjectHolo;
using UnityEngine;

public class EHTako : EHBaseProjectile
{
    public override void OnLaunchProjectile(FVector2 LaunchDirection)
    {
        base.OnLaunchProjectile(LaunchDirection);
        r_Scale = new FVector2(Mathf.Sign(LaunchDirection.X), 1);
    }
}
