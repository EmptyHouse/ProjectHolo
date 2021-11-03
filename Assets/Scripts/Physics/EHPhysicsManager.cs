using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class EHPhysicsManager : EHBaseGameManager, ITickable
{
    private List<EHPhysics2D> PhysicsList = new List<EHPhysics2D>();
    private List<EHBoxCollider2D> BoxColliderList = new List<EHBoxCollider2D>();

    public override void Initialize(GameConfig gameConfig)
    {
        base.Initialize(gameConfig);
        foreach (EHPhysics2D physicsComponent in EHMainGameOverseer.Instance.GetGameEnvironmentTransform().GetComponentsInChildren<EHPhysics2D>())
        {
            PhysicsList.Add(physicsComponent);
        }
        foreach (EHBoxCollider2D boxCollider in EHMainGameOverseer.Instance.GetGameEnvironmentTransform().GetComponentsInChildren<EHBoxCollider2D>())
        {
            BoxColliderList.Add(boxCollider);
        }
    }

    public override void Tick()
    {
        base.Tick();
        foreach (EHPhysics2D physicsComponent in PhysicsList)
        {
            physicsComponent.UpdatePhysics();
        }
        foreach (EHBoxCollider2D boxCollider in BoxColliderList)
        {
            boxCollider.UpdateColliderSize();
        }
    }
}
