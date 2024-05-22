using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class EHKFPCrew : MonoBehaviour
{
    [SerializeField] private SpriteRenderer HairSprite;
    [SerializeField] private Sprite[] HairSprites;
    private void Awake()
    {
        HairSprite.sprite = HairSprites[Random.Range(0, HairSprites.Length)];
    }
    
    
}
