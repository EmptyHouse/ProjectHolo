using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;

public class EHCharacterSelectController : MonoBehaviour
{
    public UnityAction<int> OnSubmitPressed;
    public UnityAction<int> OnCancelPressed;

    public UnityAction<int, int> OnHorizontalInput;
    public UnityAction<int, int> OnVerticalInput;
    
    private PlayerInput AssignedPlayerInput;
    private Vector2 CachedControllerDirection;

    private void Awake()
    {
        AssignedPlayerInput = GetComponent<PlayerInput>();
    }

    private void InitializePlayerInput()
    {
        
    }

    public IEnumerator HoldDirection()
    {

        yield return null;
        
    }
    
    #region input events
    
    #endregion input events
}
