using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName ="ControllerMapping", menuName = "ScriptableObjects/ControllerMapping", order = 1)]
public class EHControllerMapping : ScriptableObject
{
    public bool IsKeyboard = false;
    //public PlayerControllerInput[] PlayerButtonInputList;

    //private void OnValidate()
    //{
    //    for (int i = 0; i < PlayerButtonInputList.Length; ++i)
    //    {
    //        PlayerButtonInputList[i].PlayerInput = (EHPlayerController.EPlayerInput)i;
    //    }
    //}
}
