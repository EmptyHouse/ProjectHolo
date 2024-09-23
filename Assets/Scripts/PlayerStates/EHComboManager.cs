using UnityEngine;

[CreateAssetMenu(fileName = "ComboManager", menuName = "Player/ComboManager", order = 1)]
public class EHComboManager : ScriptableObject
{
    [Range(0f, 1f)] [SerializeField] private float ComboScaleDecay = 0.15f;
    [SerializeField] private int HitsBeforeComboDecay = 3;
    [SerializeField] private float MinComboScale = 0.2f;

    public float GetComboDecay(int ComboCount)
    {
        if (ComboCount <= HitsBeforeComboDecay) return 1.0f;
        int DecayPower = ComboCount - HitsBeforeComboDecay;
        float DecayValue = 1.0f;
        float AdjustedDecay = 1.0f - ComboScaleDecay;
        while (DecayPower-- > 0) DecayValue *= AdjustedDecay;
        return Mathf.Max(MinComboScale, DecayValue);
    }
}
