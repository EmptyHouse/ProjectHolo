using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class TestJoystickInputUI : MonoBehaviour
{
    public Color OffColor;
    public Color OnColor;

    public Image[] ButtonInputs;

    #region monobehaviour methods
    private void Start()
    {
        UpdateInputs();
    }

    private void Update()
    {
        
        UpdateInputs();
        
    }
    #endregion monobehaviour methods

    private void UpdateInputs()
    {
        //for (int i = 0; i < ButtonInputs.Length; ++i)
        //{
        //    KeyCode keyToCheck = (KeyCode)((int)KeyCode.JoystickButton0 + i);
        //    ButtonInputs[i].color = Input.GetKey(keyToCheck) ? OnColor : OffColor;
        //    if (Input.GetKeyDown(keyToCheck))
        //    {
        //        Debug.Log(keyToCheck);
        //    }
        //}
    }
}
