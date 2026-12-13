using System.Collections;
using System.Collections.Generic;
using EmptyHouseGames.ProjectHolo.Managers;
using UnityEngine;
using EmptyHouseGames.ProjectHolo.Network;
using EmptyHouseGames.ProjectHolo.World;

namespace EmptyHouseGames.ProjectHolo.Physics
{
    public class EHPhysicsManager : EHBaseGameManager, ISerializable
    {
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
        }

        public override void TickManager()
        {
            base.TickManager();
            // Limits for a character's position (root X), not for its collider: every character reaches the same edge
            // no matter how wide its pushbox is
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
                
                if (!Collider.IgnoreWallCollision)
                {
                    anyEnvironmentAdjustment |= ClampToWalls(Collider, MinX, MaxX);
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
                        CalculateColliderSweeps(BoxColliderList[i], BoxColliderList[j], MinX, MaxX);
                    }
                }
            }

            for (int i = 0; i < BoxColliderList.Count; ++i)
            {
                BoxColliderList[i].PreviousAnimLayer = BoxColliderList[i].AnimLayer;
            }
        }

        /// <summary>
        /// Keeps a collider's position (root X) inside [MinX, MaxX] and sets its wall state from that position.
        /// Returns true if the position was moved
        /// </summary>
        private static bool ClampToWalls(EHBoxCollider2D Collider, float MinX, float MaxX)
        {
            FVector2 Position = Collider.GetActorPosition();
            if (Position.X <= MinX)
            {
                Collider.SetActorPosition(new FVector2(MinX, Position.Y));
                Collider.CachedPhysics.r_Velocity = new FVector2(0, Collider.CachedPhysics.r_Velocity.Y);
                Collider.SetWallCollisionState(EWallCollision.WallLeft);
                return true;
            }
            if (Position.X >= MaxX)
            {
                Collider.SetActorPosition(new FVector2(MaxX, Position.Y));
                Collider.CachedPhysics.r_Velocity = new FVector2(0, Collider.CachedPhysics.r_Velocity.Y);
                Collider.SetWallCollisionState(EWallCollision.WallRight);
                return true;
            }
            Collider.SetWallCollisionState(EWallCollision.None);
            return false;
        }

        /// <summary>
        /// 
        /// </summary>
        /// <param name="Collider1"></param>
        /// <param name="Collider2"></param>
        public void CalculateColliderSweeps(EHBoxCollider2D Collider1, EHBoxCollider2D Collider2, float MinX, float MaxX)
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
            Collider1.UpdateColliderSize();
            Collider2.UpdateColliderSize();
            ResolveWallOverflow(Collider1, Collider2, MinX, MaxX);
        }

        /// <summary>
        /// When both colliders touch the same wall, picks the one that keeps the corner: a grounded character keeps it
        /// over an airborne one, otherwise whoever reached the wall first. Ties go to Collider1 so the result only
        /// depends on the collider list order, which is part of the rollback state
        /// </summary>
        private static bool Collider1HoldsCorner(EHBoxCollider2D Collider1, EHBoxCollider2D Collider2)
        {
            float Y1 = Collider1.GetActorPosition().Y;
            float Y2 = Collider2.GetActorPosition().Y;
            if (Y1 != Y2) return Y1 < Y2;
            return Collider1.r_WallCollisionFrame <= Collider2.r_WallCollisionFrame;
        }
        
        /// <summary>
        /// Separates two overlapping pushboxes. A collider that is touching a wall always pushes the other one away from
        /// that wall, so nobody can be pushed (or cross up) into the corner behind a character that is already there.
        /// </summary>
        public void PushOutHorizontally(EHBoxCollider2D Collider1, EHBoxCollider2D Collider2, bool ForcePush = false)
        {
            if (Collider1.r_WallCollisionState != EWallCollision.None &&
                Collider2.r_WallCollisionState != EWallCollision.None)
            {
                if (Collider1HoldsCorner(Collider1, Collider2))
                {
                    Collider1.PushColliderHorizontally(Collider2, Collider1.r_WallCollisionState);
                }
                else
                {
                    Collider2.PushColliderHorizontally(Collider1, Collider2.r_WallCollisionState);
                }
                return;
            }
            
            if (Collider1.r_WallCollisionState != EWallCollision.None)
            {
                Collider1.PushColliderHorizontally(Collider2, Collider1.r_WallCollisionState);
                return;
            }
            else if (Collider2.r_WallCollisionState != EWallCollision.None)
            {
                Collider2.PushColliderHorizontally(Collider1, Collider2.r_WallCollisionState);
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

        /// <summary>
        /// Runs after the push-out. If the push moved a character past a wall, that character is put back at the wall
        /// and the other character takes the displacement instead, on the side away from the wall. Done in the same
        /// tick so a corner push never leaves anyone out of bounds or overlapping for a frame.
        /// </summary>
        private void ResolveWallOverflow(EHBoxCollider2D Collider1, EHBoxCollider2D Collider2, float MinX, float MaxX)
        {
            bool Clamped1 = !Collider1.IgnoreWallCollision && ClampToWalls(Collider1, MinX, MaxX);
            bool Clamped2 = !Collider2.IgnoreWallCollision && ClampToWalls(Collider2, MinX, MaxX);
            if (!Clamped1 && !Clamped2) return;
            
            Collider1.UpdateColliderSize();
            Collider2.UpdateColliderSize();
            if (!Collider1.r_BoxRect.IsOverlappingRect(Collider2.r_BoxRect)) return;

            EHBoxCollider2D Holder;
            EHBoxCollider2D Pushed;
            if (Clamped1 && Clamped2 && Collider1.r_WallCollisionState == Collider2.r_WallCollisionState)
            {
                bool OneHolds = Collider1HoldsCorner(Collider1, Collider2);
                Holder = OneHolds ? Collider1 : Collider2;
                Pushed = OneHolds ? Collider2 : Collider1;
            }
            else
            {
                Holder = Clamped1 ? Collider1 : Collider2;
                Pushed = Clamped1 ? Collider2 : Collider1;
            }
            
            Holder.PushColliderHorizontally(Pushed, Holder.r_WallCollisionState);
            Pushed.UpdateColliderSize();
            if (!Pushed.IgnoreWallCollision && ClampToWalls(Pushed, MinX, MaxX))
            {
                // Only reachable if both pushboxes together are wider than the space between the walls
                Pushed.UpdateColliderSize();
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
        
        // How far a character's position may get from the midpoint of the two players, so both stay on screen. The
        // limit used to be checked against the collider's edge; it is now checked against the position, so the half
        // width of a standing character (0.525) is taken off to keep it stopping where it did before
        private const float HalfMaxDistance = 6.75f - 0.525f;
        
        /// <summary>
        /// Gets the limits for a character's position (root X): the stage walls (minus the stage's WallMargin) and the
        /// maximum distance between the two players
        /// </summary>
        private void GetMinMaxBoundsOfWorld(out float MinX, out float MaxX)
        {
            MinX = CachedGameWorld.MinCharacterX;
            MaxX = CachedGameWorld.MaxCharacterX;
            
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
    }
}

