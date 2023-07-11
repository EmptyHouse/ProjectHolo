using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class EHSpecialEffect : EHEffect
{
    [SerializeField]
    private bool ShowOutline;

    [SerializeField] 
    private bool ShowFadedAfterEffect;

    [SerializeField] 
    private Color OutlineColor;
    

    private List<SpriteRenderer> AfterEffectSprites;

    public override void OnBeginEffect()
    {
        base.OnBeginEffect();
        if (ShowFadedAfterEffect)
        {
            
        }
    }
}
