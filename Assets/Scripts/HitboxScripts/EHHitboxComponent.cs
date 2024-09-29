using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

public class EHHitboxComponent : EHActorComponent, ISerializable
{
    private class HitboxComponentStateHolder : EHStateHolder
    {
        public EHHitboxComponent[] AttackedHitboxComponents;
    }

    private HitboxComponentStateHolder hitboxComponentStateHolder;
    
    [SerializeField, Tooltip("Mark this true, if you do not want hitboxes to interact with friendly owners")]
    private bool IgnoreFriendlyOwner;
    // Intersection events
    public UnityAction<EHHitbox, EHHitbox> OnHitboxEntered;
    // 
    private Dictionary<EHHitbox.EHitboxType, HashSet<EHHitbox>> HitboxDictionary = new Dictionary<EHHitbox.EHitboxType, HashSet<EHHitbox>>();
    // List of Owned Hitboxes. This number should not fluctuate after first initialized
    private EHHitbox[] HitboxList;
    // Adding a set of hitbox components that we have already hit so that we do not hit the same component multiple times
    private HashSet<EHHitboxComponent> AttackedHitboxComponents = new HashSet<EHHitboxComponent>();
    private EHAttackComponent AttackComponent { get; set; }
    public EHDamageableComponent DamageableComponent { get; private set; }

    #region monobehaviour methods
    protected override void Awake()
    {
        base.Awake();
        HitboxList = GetComponentsInChildren<EHHitbox>(true);
        for (int i = 0; i < (int)EHHitbox.EHitboxType.Size; ++i)
        {
            HitboxDictionary.Add((EHHitbox.EHitboxType)i, new HashSet<EHHitbox>());
        }
        AttackComponent = GetComponent<EHAttackComponent>();
        DamageableComponent = GetComponent<EHDamageableComponent>();
        hitboxComponentStateHolder = new HitboxComponentStateHolder();
    }

    private void OnEnable()
    {
        if (EHGameInstance.Instance)
        {
            EHGameInstance.Instance.HitboxManager.AddHitboxComponent(this);
        }
    }

    private void OnDisable()
    {
        if (EHGameInstance.Instance)
        {
            EHGameInstance.Instance.HitboxManager.RemoveHitboxComponent(this);
        }
    }
    #endregion monobehaviour methods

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

        if (IsAttackingHitboxComponent(EnemyHitboxComponent, out EHHitbox ourHitbox, out EHHitbox otherHurtbox))
        {
            AttackedHitboxComponents.Add(EnemyHitboxComponent);
            OnHitboxEntered?.Invoke(ourHitbox, otherHurtbox);
        }
    }

    public bool IsAttackingHitboxComponent(EHHitboxComponent EnemyHitboxComponent, out EHHitbox OurHitbox, out EHHitbox OtherHurtbox)
    {
        OurHitbox = null;
        OtherHurtbox = null;
        
        if (EnemyHitboxComponent == null || (IgnoreFriendlyOwner && EnemyHitboxComponent.GetActorOwner() == GetActorOwner()))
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
                    OurHitbox = Hitbox;
                    OtherHurtbox = EnemyHurtbox;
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
        if (!Hitbox)
        {
            Debug.LogWarning("The hitbox being added to our component was invalid.");
        }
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
            // In the case of disabling all of our hitboxes we will reset our Attacked Hitbox Component List
            if (Hitbox.HitboxType == EHHitbox.EHitboxType.Hitbox && HitboxDictionary[Hitbox.HitboxType].Count == 0)
            {
                AttackedHitboxComponents.Clear();
            }
        }
    }
    
    #region serializable methods

    public EHStateHolder SaveStateHolder()
    {
        EHHitboxComponent[] AttackComponentList = new EHHitboxComponent[AttackedHitboxComponents.Count];
        int i = 0;
        foreach (EHHitboxComponent AttackComponent in AttackedHitboxComponents)
        {
            AttackComponentList[i++] = AttackComponent;
        }

        hitboxComponentStateHolder.AttackedHitboxComponents = AttackComponentList;
        return hitboxComponentStateHolder;
    }

    public void LoadStateHolder(EHStateHolder ReloadState)
    {
        hitboxComponentStateHolder = ReloadState as HitboxComponentStateHolder;
        AttackedHitboxComponents.Clear();
        foreach (EHHitboxComponent HitboxComponent in hitboxComponentStateHolder.AttackedHitboxComponents)
        {
            AttackedHitboxComponents.Add(HitboxComponent);
        }
    }
    #endregion
}
