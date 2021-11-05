using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

public class EHHitboxComponent : MonoBehaviour
{
    // Intersection events
    public UnityAction<EHHitboxComponent, EHHitboxComponent> OnHitboxEntered;

    // 
    private Dictionary<EHHitbox.EHitboxType, HashSet<EHHitbox>> HitboxDictionary;
    // List of Owned Hitboxes. This number should not fluctuate after first initialized
    private EHHitbox[] HitboxList;
    // Adding a set of hitbox components that we have already hit so that we do not hit the same component multiple times
    private HashSet<EHHitboxComponent> AttackedHitboxComponents = new HashSet<EHHitboxComponent>();
    public EHPlayableCharacter OwnerCharacter { get; private set; }
    public EHAttackComponent AttackComponent { get; private set; }
    public EHDamageableComponent DamageableComponent { get; private set; }

    private void Awake()
    {
        HitboxDictionary = new Dictionary<EHHitbox.EHitboxType, HashSet<EHHitbox>>();
        HitboxList = GetComponentsInChildren<EHHitbox>(true);
        for (int i = 0; i < (int)EHHitbox.EHitboxType.Size; ++i)
        {
            HitboxDictionary.Add((EHHitbox.EHitboxType)i, new HashSet<EHHitbox>());
        }
        foreach (EHHitbox Hitbox in HitboxList)
        {
            if (Hitbox.gameObject.activeInHierarchy)
            {
                HitboxDictionary[Hitbox.HitboxType].Add(Hitbox);
            }
            Hitbox.SetAssociatedHitboxComponent(this);
        }
        OwnerCharacter = GetComponent<EHPlayableCharacter>();
        AttackComponent = GetComponent<EHAttackComponent>();
        DamageableComponent = GetComponent<EHDamageableComponent>();
    }

    public void UpdateHitboxComponent()
    {
        foreach (EHHitbox Hitbox in HitboxList)
        {
            if (Hitbox.gameObject.activeInHierarchy)
            {
                Hitbox.UpdateHitbox();
            }
        }
    }

    public void CheckHitboxComponentCollision(EHHitboxComponent EnemyHitboxComponent)
    {
        if (AttackedHitboxComponents.Contains(EnemyHitboxComponent))
        {
            return;
        }
        if (IsAttackingHitboxComponent(EnemyHitboxComponent))
        {
            Debug.Log(EnemyHitboxComponent.name + " Was Hit!");
            AttackedHitboxComponents.Add(EnemyHitboxComponent);
            OnHitboxEntered?.Invoke(this, EnemyHitboxComponent);
        }
    }

    public bool IsAttackingHitboxComponent(EHHitboxComponent EnemyHitboxComponent)
    {
        if (EnemyHitboxComponent != null && EnemyHitboxComponent.OwnerCharacter == OwnerCharacter)
        {
            return false;
        }
        HashSet<EHHitbox> EnemyHurtboxes = EnemyHitboxComponent.HitboxDictionary[EHHitbox.EHitboxType.Hurtbox];
        foreach (EHHitbox Hitbox in HitboxDictionary[EHHitbox.EHitboxType.Hitbox])
        {
            foreach (EHHitbox EnemyHurtbox in EnemyHurtboxes)
            {
                if (Hitbox.IsHitboxOverlapping(EnemyHurtbox))
                {
                    return true;
                }
            }
        }
        return false;
    }

    // Get all hitboxes of type that are conneccted to this hitbox component
    public HashSet<EHHitbox> GetHitboxesOfType(EHHitbox.EHitboxType HitboxType)
    {
        if (HitboxDictionary.ContainsKey(HitboxType))
        {
            return HitboxDictionary[HitboxType];
        }
        return null;
    }

    public void AddHitbox(EHHitbox Hitbox)
    {
        if (!HitboxDictionary[Hitbox.HitboxType].Add(Hitbox))
        {
            Debug.LogWarning("This Hitbox was already added to our set");
        }
        
    }

    public void RemoveHitbox(EHHitbox Hitbox)
    {
        if (!HitboxDictionary[Hitbox.HitboxType].Remove(Hitbox))
        {
            Debug.LogWarning("Could not remove hitbox. Perhaps you changed the hitbox type without using SetHitboxType");
        }
        else
        {
            if (Hitbox.HitboxType == EHHitbox.EHitboxType.Hitbox && HitboxDictionary[Hitbox.HitboxType].Count == 0)
            {
                AttackedHitboxComponents.Clear();
            }
        }
    }
}
