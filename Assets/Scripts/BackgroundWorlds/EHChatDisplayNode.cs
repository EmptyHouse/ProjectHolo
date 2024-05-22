using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class EHChatDisplayNode : MonoBehaviour
{
    [SerializeField] private Color[] PfPColors;
    [SerializeField] private SpriteRenderer PfP;
    [SerializeField] private Transform TextSprite;
    
    public void GenerateRandomText()
    {
        PfP.color = PfPColors[Random.Range(0, PfPColors.Length)];
        TextSprite.localScale = new Vector3(Random.Range(5f, 30f), 1, 1);
    }
}
