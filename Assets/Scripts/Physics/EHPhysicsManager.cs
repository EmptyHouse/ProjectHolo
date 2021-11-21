using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class EHPhysicsManager : EHBaseGameManager
{
    private List<EHPhysics2D> PhysicsList = new List<EHPhysics2D>();
    // NOTE: Make this a specific Physics collider list instead of just every type of collider. Static colliders do not need to updated every frame like physics colilders
    private List<EHBoxCollider2D> BoxColliderList = new List<EHBoxCollider2D>();

    public override void Initialize(EHGameConfig gameConfig)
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

    public override void TickManager()
    {
        base.TickManager();
        foreach (EHPhysics2D physicsComponent in PhysicsList)
        {
            physicsComponent.UpdatePhysics();
        }
        foreach (EHBoxCollider2D Collider in BoxColliderList)
        {
            if (Collider.CachedPhysics.Position.Y < 0)
            {
                Collider.CachedPhysics.SetPosition(new FVector2(Collider.CachedPhysics.Position.X, 0));
                Collider.CachedPhysics.Velocity = new FVector2(Collider.CachedPhysics.Velocity.X, 0);
            }
        }
        foreach (EHBoxCollider2D boxCollider in BoxColliderList)
        {
            boxCollider.UpdateColliderSize();
        }
        for (int i = 0; i < BoxColliderList.Count - 1; ++i)
        {
            for (int j = i + 1; j < BoxColliderList.Count; ++j)
            {
                CalculateColliderSweeps(BoxColliderList[i], BoxColliderList[j]);
            }
        }
        
    }

    public void CalculateColliderSweeps(EHBoxCollider2D Collider1, EHBoxCollider2D Collider2)
    {
        if (Collider1.IsIntersetingCollider(Collider2))
        {
            if (Collider1.CachedPhysics && Collider2.CachedPhysics)
            {
                float X1Vel = Collider1.CachedPhysics.Velocity.X;
                float X2Vel = Collider2.CachedPhysics.Velocity.X;
                float VelOffset;
                if (Mathf.Sign(X1Vel) == Mathf.Sign(X2Vel))
                {
                    VelOffset = Mathf.Sign(X1Vel) * Mathf.Max(Mathf.Abs(X1Vel), Mathf.Abs(X2Vel));
                }
                else
                {
                    VelOffset = X1Vel + X2Vel;
                }
                float OffsetX1 = (VelOffset - X1Vel) * EHTime.DeltaTime;
                float offsetX2 = (VelOffset - X2Vel) * EHTime.DeltaTime;
                Collider1.CachedPhysics.SetPosition(Collider1.CachedPhysics.Position + new FVector2(OffsetX1, 0));
                Collider2.CachedPhysics.SetPosition(Collider2.CachedPhysics.Position + new FVector2(offsetX2, 0));
            }
        }
    }
}
