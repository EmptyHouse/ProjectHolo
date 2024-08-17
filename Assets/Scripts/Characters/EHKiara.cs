
using UnityEngine;

public class EHKiara : EHPlayableCharacter
{
    [SerializeField] private EHParryEffect ParryEffectPrefab;

    public EHParryEffect GetParryEffect() => ParryEffectPrefab;
    
    
}
