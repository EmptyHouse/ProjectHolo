using TMPro;

using UnityEngine;
using UnityEngine.UI;

public class EHComboCounter : MonoBehaviour
{
    private readonly int Anim_HitComboAnimation = Animator.StringToHash("OnHitAnimation");
    private Animator Anim;
    [SerializeField]
    private TMP_Text ComboCountText;
    [SerializeField] 
    private TMP_Text DamageText;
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

    private void OnComboCountUpdated(FComboData ComboData)
    {
        if (ComboData.ComboCount <= 1) return;

        ComboCountText.text = ComboData.ComboCount.ToString();
        DamageText.text = ComboData.ComboDamage.ToString();
        
        Anim.Play(Anim_HitComboAnimation, -1, 0f);
    }
}
