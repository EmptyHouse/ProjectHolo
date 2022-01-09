using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace EmptyHouseGames.ProjectHolo.Core
{
    public class EHBaseGameMode : MonoBehaviour
    {
        protected EHGameState GameState;
        protected EHWorldTimeManager WorldTimeManager;

        protected virtual void Awake()
        {

        }

        protected virtual void Start()
        {
            GameState = EHGameInstance.Instance.GameState;
        }

        protected virtual void FixedUpdate()
        {
        }

        public virtual MonoBehaviour InstantiateActor(MonoBehaviour Actor, FVector2 Position)
        {
            return Instantiate<MonoBehaviour>(Actor, Position, Quaternion.identity);
        }
    }
}

