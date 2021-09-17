using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

public class EHHitboxComponent : MonoBehaviour
{
    public UnityAction<EHHitbox, EHHitbox> OnHitboxEntered;
    public UnityAction<EHHitbox, EHHitbox> OnHitboxExit;

    private Dictionary<EHHitbox.EHitboxType, HashSet<EHHitbox>> ConnectedHitboxes;
    private EHHitbox[] HitboxList;

    // Adding a set of hitbox components that we have already hit so that we do not hit the same component multiple times
    private HashSet<EHHitboxComponent> AttackedHitboxComponents = new HashSet<EHHitboxComponent>();

    private void Awake()
    {
        ConnectedHitboxes = new Dictionary<EHHitbox.EHitboxType, HashSet<EHHitbox>>();
        List<EHHitbox> HitboxTempList = new List<EHHitbox>();
        foreach (EHHitbox Hitbox in GetComponentsInChildren<EHHitbox>())
        {
            ConnectedHitboxes[Hitbox.HitboxType].Add(Hitbox);
            HitboxTempList.Add(Hitbox);
        }
        HitboxList = HitboxTempList.ToArray();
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
