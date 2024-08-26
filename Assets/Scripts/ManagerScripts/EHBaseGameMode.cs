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
            #if UNITY_ANDROID
            Application.targetFrameRate = 30;
            #endif
        }
        
        protected virtual void Start()
        {
        }

        protected virtual void FixedUpdate()
        {
        }

        public virtual void InitializeGameMode(FWorldSettings WorldSettings)
        {

        }

        /// <summary>
        /// In order to appropriately maintain the replication order for our actors, InstantiateActor should be used
        /// for any actor that is created at runtime 
        /// </summary>
        /// <param name="Actor"></param>
        /// <param name="Position"></param>
        /// <typeparam name="T"></typeparam>
        /// <returns></returns>
        public virtual T InstantiateObject<T>(T Actor, FVector2 Position) where T : MonoBehaviour
        {
            return Instantiate(Actor, new Vector3(Position.X, Position.Y, Actor.transform.position.z), Quaternion.identity);
        }

        public virtual void DestroyActor(MonoBehaviour Actor)
        {
            Destroy(Actor.gameObject);
        }

        public virtual void OnBackgroundWorldReady()
        {
            
        }
    }
}

