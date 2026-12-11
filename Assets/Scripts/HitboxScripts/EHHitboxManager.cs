using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using EmptyHouseGames.ProjectHolo.Network;

namespace EmptyHouseGames.ProjectHolo.Hitbox
{
    public class EHHitboxManager : EHBaseGameManager, ISerializable
    {
        private List<EHHitboxComponent> HitboxComponentList = new List<EHHitboxComponent>();

        #region override methods
        public override void TickManager()
        {
            base.TickManager();
            foreach (EHHitboxComponent HitboxComponent in HitboxComponentList)
            {
                HitboxComponent.UpdateHitboxComponent();
            }
            for (int i = 0; i < HitboxComponentList.Count - 1; ++i)
            {
                for (int j = i + 1; j < HitboxComponentList.Count; ++j)
                {
                    HitboxComponentList[i].CheckHitboxComponentCollision(HitboxComponentList[j]);
                    HitboxComponentList[j].CheckHitboxComponentCollision(HitboxComponentList[i]);
                }
            }
        }
        #endregion override methods
        public void AddHitboxComponent(EHHitboxComponent HitboxComponent)
        {
            if (HitboxComponent == null)
            {
                Debug.LogWarning("Trying to add a Hitbox Component that was null or destroyed");
                return;
            }
            if (HitboxComponentList.Contains(HitboxComponent))
            {
                Debug.LogWarning("Hitbox component has already been added to the hitbox manager. Perhaps we are reinitializing somewhere?");
                return;
            }
            HitboxComponentList.Add(HitboxComponent);
        }

        public void RemoveHitboxComponent(EHHitboxComponent HitboxComponent)
        {
            if (HitboxComponent == null)
            {
                Debug.LogWarning("Hitbox Component was null");
                return;
            }
            if (!HitboxComponentList.Contains(HitboxComponent))
            {
                Debug.LogWarning("Hitbox component was not found in this list. Perhaps you already removed it");
            }
            HitboxComponentList.Remove(HitboxComponent);
        }

        private struct FHitboxInteraction
        {
            public EHHitbox[] Hitboxes;
        }

        public void WriteState(EHStateWriter Writer)
        {
            Writer.WriteRefList(HitboxComponentList, "HitboxComponentList");
        }

        public void ReadState(EHStateReader Reader)
        {
            Reader.ReadRefListInto(HitboxComponentList);
        }
    }
}