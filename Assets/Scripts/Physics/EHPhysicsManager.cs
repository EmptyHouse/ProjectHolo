using System.Collections;
using System.Collections.Generic;
using EmptyHouseGames.ProjectHolo.Managers;
using UnityEngine;
using EmptyHouseGames.ProjectHolo.Network;
using EmptyHouseGames.ProjectHolo.World;

namespace EmptyHouseGames.ProjectHolo.Physics
{
    public class EHPhysicsManager : EHBaseGameManager, ISerializable, IRollbackState
    {
        private class PhysicsManagerStateHolder : EHStateHolder
        {
            public List<EHPhysics2D> PhysicsList;
            public List<EHBoxCollider2D> BoxColliderList;
        }

        private PhysicsManagerStateHolder physicsManagerStateHolder;
        // List of all physics components in our scene. A List, not a HashSet: a HashSet's order depends on everything that
        // was ever added and removed, so it can come back in a different order after a rollback
        private List<EHPhysics2D> PhysicsList = new List<EHPhysics2D>();
        
        // NOTE: Make this a specific Physics collider list instead of just every type of collider. Static colliders do not need to updated every frame like physics colilders
        private List<EHBoxCollider2D> BoxColliderList = new List<EHBoxCollider2D>();
        // A reference to the game world. Primarily used to calculate the bounds of the world so players can not go passed them
        private EHGameWorld CachedGameWorld;

        public override void Initialize()
        {
            base.Initialize();
            if (EHGameInstance.Instance.GameMode == null || !(EHGameInstance.Instance.GameMode is EHLocalGameMode))
                return;
            CachedGameWorld = ((EHLocalGameMode) EHGameInstance.Instance.GameMode).GameWorldSettings;
            physicsManagerStateHolder = new PhysicsManagerStateHolder();
        }

        // 
        public override void TickManager()
        {
            base.TickManager();
            GetMinMaxBoundsOfWorld(out float MinX, out float MaxX);
            foreach (EHPhysics2D physicsComponent in PhysicsList)
            {
                physicsComponent.UpdatePhysics();
            }

            foreach (EHBoxCollider2D boxCollider2D in BoxColliderList)
            {
                boxCollider2D.UpdateColliderSize();
            }

            foreach (EHBoxCollider2D Collider in BoxColliderList)
            { 
                
                bool anyEnvironmentAdjustment = false;
                if (Collider.GetActorPosition().Y < 0)
                {
                    Collider.SetActorPosition(new FVector2(Collider.GetActorPosition().X, 0));
                    Collider.CachedPhysics.r_Velocity = new FVector2(Collider.CachedPhysics.r_Velocity.X, 0);
                    anyEnvironmentAdjustment = true;
                }
                
                if (Collider.IgnoreWallCollision) continue;
                // Make it so that the player can not go passed the left most bounds
                if (Collider.r_BoxRect.MinBounds.X <= MinX)
                {
                    Collider.SetActorPosition(new FVector2(MinX + Collider.ColliderSize.X / 2f
                        , Collider.GetActorPosition().Y));
                    Collider.CachedPhysics.r_Velocity = new FVector2(0, Collider.CachedPhysics.r_Velocity.Y);
                    anyEnvironmentAdjustment = true;
                    Collider.SetWallCollisionState(EWallCollision.WallLeft);
                }
                // make it so that the player can not go passed the right most bounds
                else if (Collider.r_BoxRect.MaxBounds.X >= MaxX)
                {
                    Collider.SetActorPosition(new FVector2(MaxX - Collider.ColliderSize.X / 2f,
                        Collider.GetActorPosition().Y));
                    Collider.CachedPhysics.r_Velocity = new FVector2(0, Collider.CachedPhysics.r_Velocity.Y);
                    anyEnvironmentAdjustment = true;
                    Collider.SetWallCollisionState(EWallCollision.WallRight);
                }
                else
                {
                    Collider.SetWallCollisionState(EWallCollision.None);
                }

                if (anyEnvironmentAdjustment)
                {
                    Collider.UpdateColliderSize();
                }
            }

            for (int i = 0; i < BoxColliderList.Count - 1; ++i)
            {
                for (int j = i + 1; j < BoxColliderList.Count; ++j)
                {
                    if (!UnityEngine.Physics.GetIgnoreLayerCollision(BoxColliderList[i].AnimLayer,
                            BoxColliderList[j].AnimLayer))
                    {
                        CalculateColliderSweeps(BoxColliderList[i], BoxColliderList[j]);
                    }
                }
            }

            for (int i = 0; i < BoxColliderList.Count; ++i)
            {
                BoxColliderList[i].PreviousAnimLayer = BoxColliderList[i].AnimLayer;
            }
        }

        /// <summary>
        /// 
        /// </summary>
        /// <param name="Collider1"></param>
        /// <param name="Collider2"></param>
        public void CalculateColliderSweeps(EHBoxCollider2D Collider1, EHBoxCollider2D Collider2)
        {
            if (!Collider1.IsIntersectingCollider(Collider2)) return;
            if (!Collider1.CachedPhysics || !Collider2.CachedPhysics) return;
            
            float X1Vel = Collider1.CachedPhysics.r_Velocity.X * Collider1.ActorDeltaTime;
            float X2Vel = Collider2.CachedPhysics.r_Velocity.X * Collider2.ActorDeltaTime;
            
            float VelOffset;
            if (Mathf.Sign(X1Vel) == Mathf.Sign(X2Vel))
            {
                VelOffset = Mathf.Sign(X1Vel) * Mathf.Max(Mathf.Abs(X1Vel), Mathf.Abs(X2Vel));
            }
            else
            {
                VelOffset = X1Vel + X2Vel;
            }

            float OffsetX1 = (VelOffset - X1Vel);
            float offsetX2 = (VelOffset - X2Vel);
            Collider1.CachedPhysics.SetActorPosition(Collider1.CachedPhysics.GetActorPosition() + new FVector2(OffsetX1, 0));
            Collider2.CachedPhysics.SetActorPosition(Collider2.CachedPhysics.GetActorPosition() + new FVector2(offsetX2, 0));
            Collider1.UpdateColliderSize();
            Collider2.UpdateColliderSize();
            PushOutHorizontally(Collider1, Collider2,
                Collider1.PreviousAnimLayer != Collider1.AnimLayer ||
                Collider2.PreviousAnimLayer != Collider2.AnimLayer);
        }
        
        /// <summary>
        /// Need to figure out issues with pushing character along wall while one is in the air. 
        /// </summary>aaaa
        /// <param name="Collider1"></param>
        /// <param name="Collider2"></param>
        public void PushOutHorizontally(EHBoxCollider2D Collider1, EHBoxCollider2D Collider2, bool ForcePush = false)
        {
            if (Collider1.r_WallCollisionState != EWallCollision.None &&
                Collider2.r_WallCollisionState != EWallCollision.None)
            {
                if (Collider1.GetActorPosition().Y > Collider2.GetActorPosition().Y)
                {
                    Collider2.PushColliderHorizontally(Collider1, Collider2.r_WallCollisionState);
                    return;
                }
                else if (Collider1.r_WallCollisionFrame < Collider2.r_WallCollisionFrame)
                {
                    Collider1.PushColliderHorizontally(Collider2, Collider1.r_WallCollisionState);
                    return;
                }
                else
                {
                    Collider2.PushColliderHorizontally(Collider1, Collider2.r_WallCollisionState);
                    return;
                }
            }
            
            if (Collider1.r_WallCollisionState != EWallCollision.None)
            {
                Collider1.PushColliderHorizontally(Collider2);
                return;
            }
            else if (Collider2.r_WallCollisionState != EWallCollision.None)
            {
                Collider2.PushColliderHorizontally(Collider1);
                return;
            }
            
            if (Collider1.GetActorPosition().Y > Collider2.GetActorPosition().Y)
            {
                Collider1.PushColliderHorizontally(Collider2);
                return;
            }
            if (Collider2.GetActorPosition().Y > Collider1.GetActorPosition().Y)
            {
                Collider2.PushColliderHorizontally(Collider1);
                return;
            }

            if (Collider1.r_BoxRect.MaxBounds.X < Collider2.r_BoxRect.MinBounds.X)
            {
                return;
            }

            if (ForcePush)
            {
                Collider1.PushColliderHorizontally(Collider2, Collider1.r_WallCollisionState);
            }
        }

        public void AddPhysicsComponent(EHPhysics2D PhysicsComponent)
        {
            if (!PhysicsComponent)
            {
                Debug.LogWarning("Null or disabled physics component added to our physics manager");
                return;
            }

            if (PhysicsList.Contains(PhysicsComponent))
            {
                Debug.LogWarning("PhysicsComponent was already added to our list: " + PhysicsComponent.name);
                return;
            }
            PhysicsList.Add(PhysicsComponent);
        }

        public void RemovePhysicsComponent(EHPhysics2D PhysicsComponent)
        {
            if (PhysicsComponent == null)
            {
                Debug.LogWarning("The physics component that was passed in was null");
            }
            if (!PhysicsList.Remove(PhysicsComponent))
            {
                Debug.LogWarning("The physics component was not found in our list, perhaps it was deleted/removed earlier");
            }
        }

        public void AddColliderComponent(EHBoxCollider2D BoxCollider)
        {
            if (BoxCollider == null)
            {
                Debug.LogWarning("Box Collider Was null");
                return;
            }
            if (BoxColliderList.Contains(BoxCollider))
            {
                Debug.LogWarning("Box Collider was already added to our list: " + BoxCollider.name);
                return;
            }
            BoxColliderList.Add(BoxCollider);
        }

        public void RemoveColliderComponent(EHBoxCollider2D BoxCollider)
        {
            if (BoxCollider == null)
            {
                Debug.Log("Box Collider Was Null");
                return;
            }
            if (!BoxColliderList.Contains(BoxCollider))
            {
                Debug.LogWarning("Box Collider was not found in our list. Perhaps it was removed earlier: " + BoxCollider.name);
                return;
            }
            BoxColliderList.Remove(BoxCollider);
        }
        
        private const float HalfMaxDistance = 6.75f;
        private void GetMinMaxBoundsOfWorld(out float MinX, out float MaxX)
        {
            MinX = CachedGameWorld.MinBounds;
            MaxX = CachedGameWorld.MaxBounds;
            
            EHGameState GameState = EHGameInstance.Instance.GameState;
            if (GameState.PlayerControllers.Count < 2)
            {
                return;
            }
            float Player1X = GameState.PlayerControllers[0].PossessedCharacter.GetLocation().X;
            float Player2X = GameState.PlayerControllers[1].PossessedCharacter.GetLocation().X;
            float Mid = (Player1X + Player2X) * 0.5f;
            MaxX = Mathf.Min(Mid + HalfMaxDistance, MaxX);
            MinX = Mathf.Max(Mid - HalfMaxDistance, MinX);
        }

        public bool UsesBinaryState => true;

        public void WriteState(EHStateWriter Writer)
        {
            Writer.WriteRefList(PhysicsList, "PhysicsList");
            Writer.WriteRefList(BoxColliderList, "BoxColliderList");
        }

        public void ReadState(EHStateReader Reader)
        {
            Reader.ReadRefListInto(PhysicsList);
            Reader.ReadRefListInto(BoxColliderList);
        }

        // Legacy holder path. Not used while UsesBinaryState is true; removed when the migration is finished
        public EHStateHolder SaveStateHolder()
        {
            physicsManagerStateHolder.PhysicsList = new List<EHPhysics2D>(PhysicsList);
            physicsManagerStateHolder.BoxColliderList = new List<EHBoxCollider2D>(BoxColliderList);
            return physicsManagerStateHolder;
        }

        public void LoadStateHolder(EHStateHolder ReloadState)
        {
            physicsManagerStateHolder = ReloadState as PhysicsManagerStateHolder;
            // Copy so the live collections never change the saved state we loaded from
            PhysicsList = new List<EHPhysics2D>(physicsManagerStateHolder.PhysicsList);
            BoxColliderList = new List<EHBoxCollider2D>(physicsManagerStateHolder.BoxColliderList);
        }
    }
}

