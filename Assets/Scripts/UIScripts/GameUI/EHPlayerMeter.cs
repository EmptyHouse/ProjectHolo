using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class EHPlayerMeter : MonoBehaviour
{
    [SerializeField]
    private Color[] MeterColors;
    [SerializeField] 
    private Image MeterFrontImage;
    [SerializeField] 
    private Image MeterBackImage;
    [SerializeField]
    private TMP_Text MeterText;
    [SerializeField]
    private int TestMeterProgress;
    
    
    #region monobehaviour methods
    private void OnValidate()
    {
        if (Application.isPlaying) return;
        SetMeterProgress(TestMeterProgress);
    }
    #endregion monobehaviour methods

    public void InitializeBindCharacter(EHPlayableCharacter PlayableCharacter)
    {
        PlayableCharacter.CharacterController.PlayerState.OnMeterUpdated += SetMeterProgress;
        SetMeterProgress(PlayableCharacter.CharacterController.PlayerState.r_TotalMeter);
    }

    private void SetMeterLevel(int MeterLevel)
    {
        int AdjustedMeterLevel = Mathf.Clamp(MeterLevel, 0, MeterColors.Length - 1);
        MeterText.text = MeterLevel.ToString();
        MeterFrontImage.color = MeterColors[AdjustedMeterLevel];
        //MeterBackImage.color = MeterColors[AdjustedMeterLevel] - new Color(.5f, .5f, .5f, 0);;
    }

    private void SetMeterProgress(int TotalMeter)
    {
        SetMeterLevel(TotalMeter / EHPlayerState.MeterIncrements);
        int RemainingMeter = TotalMeter;
        // if (TotalMeter >= EHPlayerState.MeterIncrements * EHPlayerState.MaxMeterBars)
        // {
        //     RemainingMeter = EHPlayerState.MeterIncrements;
        // }
        // else
        // {
        //     RemainingMeter = TotalMeter % EHPlayerState.MeterIncrements;
        // }

        MeterFrontImage.fillAmount = (float) RemainingMeter / (EHPlayerState.MaxMeterBars * EHPlayerState.MeterIncrements);
    }
}
