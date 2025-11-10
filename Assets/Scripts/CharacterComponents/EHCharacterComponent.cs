using UnityEngine;
using EmptyHouseGames.ProjectHolo.Characters;

namespace EmptyHouseGames.ProjectHolo.CharacterComponent
{
    /// <summary>
    /// BaseCharacterComponent is a component behaviour that requires a PlayableCharacter class to be attached to the gameObject
    /// </summary>
    [RequireComponent(typeof(EHPlayableCharacter))]
    public class EHCharacterComponent : EHActorComponent
    {
        public EHPlayableCharacter AssociatedCharacter { get; private set; }
    
        protected override void Awake()
        {
            base.Awake();
            AssociatedCharacter = (EHPlayableCharacter)AssociatedActor;
        
        }
    }
}

