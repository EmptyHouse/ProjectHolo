using System.Collections;
using System.Collections.Generic;
using UnityEngine.Events;
using UnityEngine;
using EmptyHouseGames.ProjectHolo;

// Our UI controller strictly handles menus and does not need to be included in our Game Overseer tick. It is not
// vital that our UI Controller is persisted
public class EHUIController : MonoBehaviour
{
    //
    [System.Serializable]
    private struct FUIButtonInput
    {
        public EUIButtonInput ButtonInput;
        public KeyCode PlayerKey;
    }

    public enum EUIButtonInput
    {
        Submit,
        Cancel,
        Size,
    }

    public UnityAction<FVector2Int> OnDirectionalEvent;
    public UnityAction<EUIButtonInput> OnButtonEvent;

    [SerializeField]
    private FUIButtonInput[] ButtonInputBindings = new FUIButtonInput[0];
    public float DelayBeforeRepeat = .5f;
    public float TimeBetweenRepeat = .2f;

    #region override methods
    private void Awake()
    {
        
    }

    private void Update()
    {
        
    }

    private void OnValidate()
    {
        if (ButtonInputBindings.Length != (int)EUIButtonInput.Size)
        {
            FUIButtonInput[] TempUIButtonInput = new FUIButtonInput[(int)EUIButtonInput.Size];
            for (int i = 0; i < Mathf.Min(TempUIButtonInput.Length, ButtonInputBindings.Length); ++i)
            {
                TempUIButtonInput[i] = ButtonInputBindings[i];
            }
            for (int i = ButtonInputBindings.Length - 1; i < TempUIButtonInput.Length; ++i)
            {
                TempUIButtonInput[i].ButtonInput = (EUIButtonInput)i;
            }
            ButtonInputBindings = TempUIButtonInput;
        }
    }
    #endregion override methods
}
