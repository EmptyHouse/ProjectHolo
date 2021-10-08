using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class EHHitboxManager : EHBaseGameManager
{
    private List<EHHitboxComponent> HitboxComponentList;

    #region override methods
    public override void Initialize(EHMainGameOverseer Overseer) 
    {
        base.Initialize(Overseer);
        HitboxComponentList = new List<EHHitboxComponent>();
    }

    public override void Tick()
    {
        base.Tick();
        foreach (EHHitboxComponent HitboxComponent in HitboxComponentList)
        {
            HitboxComponent.UpdateHitboxComponent();
        }
    }
    #endregion override methods

    public void CalculateHitboxInteractions()
    {

    }

    public void AddHitboxComponent(EHHitboxComponent HitboxComponent)
    {

    }

    public void RemoveHitboxComponent(EHHitboxComponent HitboxComponent)
    {

    }

    private struct FHitboxInteraction
    {
        public EHHitbox[] Hitboxes;
    }
}
