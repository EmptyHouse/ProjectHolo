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
    [SerializeField] private Color ComboBreakColor;

    private Color DefaultColor;
    private int PreviousCount;
    #region monobehaviour methods

    private void Awake()
    {
        Anim = GetComponent<Animator>();
        DefaultColor = ComboCountText.color;
    }
    #endregion monobehaviour methods
    
    public void InitializeBindToCharacter(EHPlayableCharacter Character)
    {
        Character.CharacterController.PlayerState.OnComboCountUpdated += OnComboCountUpdated;
        Character.CharacterController.PlayerState.OnComboBreakStarted += OnComboBreakStarted;
    }

    private void OnComboCountUpdated(FComboData ComboData)
    {
        if (PreviousCount == 0) ComboCountText.color = DefaultColor;
        if (ComboData.ComboCount <= 1)
        {
            PreviousCount = ComboData.ComboCount;
            return;
        }
        
        ComboCountText.text = ComboData.ComboCount.ToString();
        DamageText.text = ComboData.ComboDamage.ToString();
        Anim.Play(Anim_HitComboAnimation, -1, 0f);
        PreviousCount = ComboData.ComboCount;
    }

    private void OnComboBreakStarted()
    {
        ComboCountText.color = ComboBreakColor;
    }
}
