using System.Collections.Generic;
using UnityEngine;
using EmptyHouseGames.ProjectHolo.Network;
using UnityEngine.Events;

using EmptyHouseGames.ProjectHolo.CharacterComponent;

namespace EmptyHouseGames.ProjectHolo.Hitbox
{
    public class EHHitboxComponent : EHActorComponent, ISerializable, IRollbackState
{
    private class HitboxComponentStateHolder : EHStateHolder
    {
        public UnityAction<EHHitbox, EHHitbox> OnHitboxEntered;
        public List<EHHitboxComponent> AttackedHitboxComponents;
    }

    private HitboxComponentStateHolder hitboxComponentStateHolder;
    
    [SerializeField, Tooltip("Mark this true, if you do not want hitboxes to interact with friendly owners")]
    private bool IgnoreFriendlyOwner;
    // Intersection events
    public UnityAction<EHHitbox, EHHitbox> OnHitboxEntered;
    // 
    // Active hitboxes by type, always sorted by their index in HitboxList. Collision checks use the first overlapping
    // pair, so the order must only depend on WHICH hitboxes are active, never on the order they were enabled in
    // (a rollback re-enables them in a different order). A HashSet's order depends on its add/remove history.
    private Dictionary<EHHitbox.EHitboxType, List<EHHitbox>> HitboxDictionary = new Dictionary<EHHitbox.EHitboxType, List<EHHitbox>>();
    // List of Owned Hitboxes. This number should not fluctuate after first initialized
    private EHHitbox[] HitboxList;
    // Adding a set of hitbox components that we have already hit so that we do not hit the same component multiple times
    private List<EHHitboxComponent> AttackedHitboxComponents = new List<EHHitboxComponent>();
    public EHDamageableComponent DamageableComponent { get; private set; }

    #region monobehaviour methods
    protected override void Awake()
    {
        base.Awake();
        HitboxList = GetComponentsInChildren<EHHitbox>(true);
        for (int i = 0; i < (int)EHHitbox.EHitboxType.Size; ++i)
        {
            HitboxDictionary.Add((EHHitbox.EHitboxType)i, new List<EHHitbox>());
        }
        DamageableComponent = GetComponent<EHDamageableComponent>();
        hitboxComponentStateHolder = new HitboxComponentStateHolder();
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

    private bool IsAttackingHitboxComponent(EHHitboxComponent EnemyHitboxComponent, out EHHitbox OurHitbox, out EHHitbox OtherHurtbox)
    {
        OurHitbox = null;
        OtherHurtbox = null;
        
        if (EnemyHitboxComponent == null || (IgnoreFriendlyOwner && EnemyHitboxComponent.GetActorOwner() == GetActorOwner()))
        {
            return false;
        }
        List<EHHitbox> EnemyHurtboxes = EnemyHitboxComponent.HitboxDictionary[EHHitbox.EHitboxType.Hurtbox];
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

        foreach (EHHitbox Grabbox in HitboxDictionary[EHHitbox.EHitboxType.Grabbox])
        {
            if (Grabbox.IsGrabboxOverlappingCollider(EnemyHitboxComponent))
            {
                OurHitbox = Grabbox;
                foreach (EHHitbox Hurtbox in EnemyHurtboxes)
                {
                    // Return the first hurtbox for testing...
                    OtherHurtbox = Hurtbox;
                    return true;
                }
            }
        }
        return false;
    }

    public void AddHitbox(EHHitbox Hitbox)
    {
        if (!Hitbox)
        {
            Debug.LogWarning("The hitbox being added to our component was invalid.");
        }
        List<EHHitbox> ActiveHitboxes = HitboxDictionary[Hitbox.HitboxType];
        if (ActiveHitboxes.Contains(Hitbox))
        {
            Debug.LogWarning("This Hitbox was already added to our set");
            return;
        }
        // Keep the list sorted by the hitbox's place in the prefab
        int HitboxOrder = HitboxList != null ? System.Array.IndexOf(HitboxList, Hitbox) : -1;
        int InsertIndex = ActiveHitboxes.Count;
        if (HitboxOrder >= 0)
        {
            for (int i = 0; i < ActiveHitboxes.Count; ++i)
            {
                if (System.Array.IndexOf(HitboxList, ActiveHitboxes[i]) > HitboxOrder)
                {
                    InsertIndex = i;
                    break;
                }
            }
        }
        ActiveHitboxes.Insert(InsertIndex, Hitbox);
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
            if ((Hitbox.HitboxType == EHHitbox.EHitboxType.Hitbox || Hitbox.HitboxType == EHHitbox.EHitboxType.Grabbox) 
                && HitboxDictionary[Hitbox.HitboxType].Count == 0)
            {
                AttackedHitboxComponents.Clear();
            }
        }
    }

    public int GetActiveHitboxCountByType(EHHitbox.EHitboxType HitboxType)
    {
        return HitboxDictionary[HitboxType].Count;
    }
    
    #region serializable methods

    public bool UsesBinaryState => true;

    public void WriteState(EHStateWriter Writer)
    {
        // OnHitboxEntered is not saved: EHAttackComponent subscribes once, when it is created, and never unsubscribes
        Writer.WriteRefList(AttackedHitboxComponents, "AttackedHitboxComponents");
    }

    public void ReadState(EHStateReader Reader)
    {
        Reader.ReadRefListInto(AttackedHitboxComponents);
    }

    // Legacy holder path. Not used while UsesBinaryState is true; removed when the migration is finished
    public EHStateHolder SaveStateHolder()
    {
        hitboxComponentStateHolder.AttackedHitboxComponents = new List<EHHitboxComponent>(AttackedHitboxComponents);
        hitboxComponentStateHolder.OnHitboxEntered = OnHitboxEntered;
        return hitboxComponentStateHolder;
    }

    public void LoadStateHolder(EHStateHolder ReloadState)
    {
        hitboxComponentStateHolder = ReloadState as HitboxComponentStateHolder;
        // Copy so the live list never changes the saved state we loaded from
        AttackedHitboxComponents = new List<EHHitboxComponent>(hitboxComponentStateHolder.AttackedHitboxComponents);
        OnHitboxEntered = hitboxComponentStateHolder.OnHitboxEntered;
    }
    #endregion
}
}

