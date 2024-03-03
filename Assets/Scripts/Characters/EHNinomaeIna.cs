using System.Collections;
using System.Collections.Generic;
using EmptyHouseGames.ProjectHolo;
using UnityEngine;

public class EHNinomaeIna : EHPlayableCharacter
{

    public void OnInaStartSpecialAttack()
    {
        ActorPhysics.Velocity = FVector2.Zero;
    }
}
