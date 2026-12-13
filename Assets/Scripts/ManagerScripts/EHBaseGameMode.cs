using System.Collections;
using System.Collections.Generic;
using UnityEngine;

using EmptyHouseGames.ProjectHolo.Core;
using EmptyHouseGames.ProjectHolo.Managers;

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

        protected virtual void Update()
        {
        }

        /// <summary>
        /// Game modes run the game tick here: one simulation tick per fixed step, Time.fixedDeltaTime apart
        /// (1/60 s, set by EHGameInstance on every scene load). Rendering runs at its own rate in between.
        /// </summary>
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

        /// <summary>
        /// True while this mode wants the screen kept covered: something it needs is not there yet (a stage scene loaded
        /// outside EHGameInstance.LoadLevel, an online opponent to sync with). Presentation only: holds the screen fade,
        /// never read by the simulation.
        /// </summary>
        public virtual bool IsWaitingToRevealScene => false;

        public virtual void OnBackgroundWorldReady()
        {
            
        }
    }
}

