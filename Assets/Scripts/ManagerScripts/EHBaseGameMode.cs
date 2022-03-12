using System.Collections;
using System.Collections.Generic;
using UnityEngine;

using EmptyHouseGames.ProjectHolo.Core;

namespace EmptyHouseGames.ProjectHolo.Core
{
    public class EHBaseGameMode : MonoBehaviour
    {
        protected EHGameState GameState => EHGameInstance.Instance.GameState;
        
        protected virtual void Awake()
        {

        }
        
        protected virtual void Start()
        {
        }

        protected virtual void FixedUpdate()
        {
        }

        public virtual void InitializeGameMode()
        {

        }

        public virtual T InstantiateActor<T>(T Actor, FVector2 Position) where T : MonoBehaviour
        {
            return Instantiate(Actor, new Vector3(Position.X, Position.Y, Actor.transform.position.z), Quaternion.identity);
        }
    }
}

