using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class EHHitboxManager : EHBaseGameManager
{
    private Dictionary<EHHitbox.EHitboxType, HashSet<EHHitbox>> HitboxDictionary;

    #region override methods
    public override void Initialize(EHMainGameOverseer Overseer) 
    {
        base.Initialize(Overseer);
        HitboxDictionary = new Dictionary<EHHitbox.EHitboxType, HashSet<EHHitbox>>();
        HitboxDictionary.Add(EHHitbox.EHitboxType.Hitbox, new HashSet<EHHitbox>());
        HitboxDictionary.Add(EHHitbox.EHitboxType.Hurtbox, new HashSet<EHHitbox>());
    }

    public override void Tick()
    {
        base.Tick();
    }
    #endregion override methods

    public void AddHitbox(EHHitbox Hitbox)
    {
        if (!HitboxDictionary.ContainsKey(Hitbox.HitboxType))
        {
            Debug.LogError("Could not find Hitbox Type: " + Hitbox.HitboxType);
            return;
        }
        if (!HitboxDictionary[Hitbox.HitboxType].Add(Hitbox))
        {
            Debug.LogWarning("Hitbox was already added: " + Hitbox.name);
        }
    }

    public void RemoveHitbox(EHHitbox Hitbox)
    {
        if (!HitboxDictionary.ContainsKey(Hitbox.HitboxType))
        {
            Debug.LogError("Could not find Hitbox type: " + Hitbox.HitboxType);
            return;
        }
        if (!HitboxDictionary[Hitbox.HitboxType].Remove(Hitbox))
        {
            Debug.LogWarning("Could not find hitbox in our Hitbox dictionary. Maybe it was never added");
        }
    }

    private struct FHitboxInteraction
    {
        public EHHitbox[] Hitboxes;
    }
}
