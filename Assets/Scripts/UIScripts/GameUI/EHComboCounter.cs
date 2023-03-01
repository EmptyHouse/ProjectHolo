using TMPro;

using UnityEngine;
using UnityEngine.UI;

public class EHComboCounter : MonoBehaviour
{
    private readonly int Anim_HitComboAnimation = Animator.StringToHash("OnHitAnimation");
    private Animator Anim;
    [SerializeField]
    private TMP_Text ComboCountText;
    
    #region monobehaviour methods

    private void Awake()
    {
        Anim = GetComponent<Animator>();
    }
    #endregion monobehaviour methods
    
    public void InitializeBindToCharacter(EHPlayableCharacter Character)
    {
        Character.CharacterController.PlayerState.OnComboCountUpdated += OnComboCountUpdated;
    }

    private void OnComboCountUpdated(int ComboCount)
    {
        if (ComboCount <= 1) return;

        ComboCountText.text = ComboCount.ToString();
        
        Anim.Play(Anim_HitComboAnimation, -1, 0f);
    }
}
