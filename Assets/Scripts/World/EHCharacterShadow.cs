using System;
using System.Collections;
using System.Collections.Generic;
using Unity.VisualScripting;
using UnityEngine;

public class EHCharacterShadow : MonoBehaviour
{
    public EHPlayableCharacter AssociatedCharacter { get; set; }

    private void Awake()
    {
    }

    public void LateUpdate()
    {
        transform.position = new Vector2(AssociatedCharacter.r_Position.X, 0);
    }
}
