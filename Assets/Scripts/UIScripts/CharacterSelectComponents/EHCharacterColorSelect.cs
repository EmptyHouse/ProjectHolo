using System;
using TMPro;
using UnityEngine;

namespace EmptyHouseGames.ProjectHolo.UI.CharacterSelects
{
    
}
public class EHCharacterColorSelect : MonoBehaviour
{
    private readonly int Anim_Increment = Animator.StringToHash("CharacterColorIncrement");
    private readonly int Anim_Decrement = Animator.StringToHash("CharacterColorDecrement");
    [SerializeField]
    private TMP_Text ColorSelectionText;

    private Animator Anim;
    private int Index = -1;


    private void Awake()
    {
        Anim = GetComponent<Animator>();
    }

    private void OnDisable()
    {
        Index = -1;
    }

    public void UpdateColorSelection(int ColorSelectionIndex)
    {
        int PreviousIndex = Index;
        ColorSelectionIndex += 1;
        ColorSelectionText.text = ColorSelectionIndex.ToString("00");
        Index = ColorSelectionIndex;
        int Diff = Index - PreviousIndex;
        if (PreviousIndex < 0) return;
        if (Diff == 1 || Diff < -1)
        {
            Anim?.Play(Anim_Increment, 0, 0);
        }

        else if (Diff == -1 || Diff > 1)
        {
            Anim?.Play(Anim_Decrement, 0, 0);
        }
    }
}
