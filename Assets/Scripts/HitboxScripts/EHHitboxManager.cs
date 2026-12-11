using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using EmptyHouseGames.ProjectHolo.Network;

namespace EmptyHouseGames.ProjectHolo.Hitbox
{
    public class EHHitboxManager : EHBaseGameManager, ISerializable, IRollbackState
    {
        private class HitboxManagerStateHolder : EHStateHolder
        {
            public List<EHHitboxComponent> HitboxComponentList;
        }

        private HitboxManagerStateHolder hitboxManagerStateHolder;
        private List<EHHitboxComponent> HitboxComponentList = new List<EHHitboxComponent>();

        #region override methods
        public override void Initialize() 
        {
            base.Initialize();
            hitboxManagerStateHolder = new HitboxManagerStateHolder();
        }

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

        public bool UsesBinaryState => true;

        public void WriteState(EHStateWriter Writer)
        {
            Writer.WriteRefList(HitboxComponentList, "HitboxComponentList");
        }

        public void ReadState(EHStateReader Reader)
        {
            Reader.ReadRefListInto(HitboxComponentList);
        }

        // Legacy holder path. Not used while UsesBinaryState is true; removed when the migration is finished
        public EHStateHolder SaveStateHolder()
        {
            hitboxManagerStateHolder.HitboxComponentList = new List<EHHitboxComponent>(HitboxComponentList);
            return hitboxManagerStateHolder;
        }

        public void LoadStateHolder(EHStateHolder ReloadState)
        {
            hitboxManagerStateHolder = ReloadState as HitboxManagerStateHolder;
            // Copy so the live list never changes the saved state we loaded from
            HitboxComponentList = new List<EHHitboxComponent>(hitboxManagerStateHolder.HitboxComponentList);
        }
    }
}