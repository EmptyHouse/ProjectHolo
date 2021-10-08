using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

public class EHHitboxComponent : MonoBehaviour
{
    // Intersection events
    public UnityAction<EHHitbox, EHHitbox> OnHitboxEntered;
    public UnityAction<EHHitbox, EHHitbox> OnHitboxExit;

    // 
    private Dictionary<EHHitbox.EHitboxType, HashSet<EHHitbox>> ConnectedHitboxes;
    // List of Owned Hitboxes. This number should not fluctuate after first initialized
    private EHHitbox[] HitboxList;
    // A list of Hitboxes that have been interacted with. This is to prevent running multiple hits on the same component
    private HashSet<EHHitboxComponent> HitboxComponentInteractions = new HashSet<EHHitboxComponent>();

    // Adding a set of hitbox components that we have already hit so that we do not hit the same component multiple times
    private HashSet<EHHitboxComponent> AttackedHitboxComponents = new HashSet<EHHitboxComponent>();

    private void Awake()
    {
        ConnectedHitboxes = new Dictionary<EHHitbox.EHitboxType, HashSet<EHHitbox>>();
        HitboxList = GetComponentsInChildren<EHHitbox>();
        foreach (EHHitbox Hitbox in HitboxList)
        {
            ConnectedHitboxes[Hitbox.HitboxType].Add(Hitbox);
        }
    }

    public void UpdateHitboxComponent()
    {
        foreach (EHHitbox Hitbox in HitboxList)
        {
            Hitbox.UpdateHitbox();
        }
    }

    // Get all hitboxes of type that are conneccted to this hitbox component
    public HashSet<EHHitbox> GetHitboxesOfType(EHHitbox.EHitboxType HitboxType)
    {
        if (ConnectedHitboxes.ContainsKey(HitboxType))
        {
            return ConnectedHitboxes[HitboxType];
        }
        return null;
    }

    public void AddHitbox(EHHitbox Hitbox)
    {
        if (!ConnectedHitboxes.ContainsKey(Hitbox.HitboxType))
        {
            ConnectedHitboxes.Add(Hitbox.HitboxType, new HashSet<EHHitbox>());
        }
        if (!ConnectedHitboxes[Hitbox.HitboxType].Add(Hitbox))
        {
            Debug.LogWarning("This Hitbox was already added to our set");
        }
        
    }

    public void RemoveHitbox(EHHitbox Hitbox)
    {
        if (!ConnectedHitboxes.ContainsKey(Hitbox.HitboxType))
        {
            Debug.LogWarning("could not find key for hitbox");
            return;
        }
        if (!ConnectedHitboxes[Hitbox.HitboxType].Remove(Hitbox))
        {
            Debug.LogWarning("Could not remove hitbox. Perhaps you changed the hitbox type without using SetHitboxType");
        }
    }
}
