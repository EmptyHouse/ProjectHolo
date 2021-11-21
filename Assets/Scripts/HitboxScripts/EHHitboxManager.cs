using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class EHHitboxManager : EHBaseGameManager
{
    private List<EHHitboxComponent> HitboxComponentList;

    #region override methods
    public override void Initialize(EHGameConfig gameConfig) 
    {
        base.Initialize(gameConfig);
        HitboxComponentList = new List<EHHitboxComponent>();
        
        foreach (FPlayerGameConfig PlayerConfig in gameConfig.PlayerConfigs)
        {
            if (PlayerConfig.CharacterController != null && PlayerConfig.CharacterController.CharacterToSpawn != null)
            {
                EHHitboxComponent[] CharacterHitboxComponents = PlayerConfig.CharacterController.CharacterToSpawn.GetComponentsInChildren<EHHitboxComponent>();
                if (CharacterHitboxComponents != null)
                {
                    HitboxComponentList.AddRange(CharacterHitboxComponents);
                }
            }
        }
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

    public void CalculateHitboxInteractions()
    {

    }

    private struct FHitboxInteraction
    {
        public EHHitbox[] Hitboxes;
    }
}
