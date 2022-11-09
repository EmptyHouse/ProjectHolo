using UnityEngine;

/// <summary>
/// BaseCharacterComponent is a component behaviour that requires a PlayableCharacter class to be attached to the gameObject
/// </summary>
[RequireComponent(typeof(EHPlayableCharacter))]
public class EhCharacterComponent : EHActorComponent
{
    public EHPlayableCharacter AssociatedCharacter { get; private set; }
    
    protected override void Awake()
    {
        base.Awake();
        AssociatedCharacter = (EHPlayableCharacter)AssociatedActor;
        
    }
}
