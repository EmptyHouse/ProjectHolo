using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public enum EControllerType
{
    Default,
    Xbox,
    PlayStation,
    Keyboard,
}

[CreateAssetMenu(fileName = "ButtonKeybindTable", menuName = "ScriptableObjects/ButtonKeybindTable", order = 1)]
public class EHInputBindingTable : EHDataTable<EHInputBindingRow>
{
    public EHInputBindingRow GetInputByPath(string InputPath)
    {
        foreach (EHInputBindingRow Row in Rows)
        {
            if (InputPath == Row.InputPath)
            {
                return Row;
            }
        }

        return null;
    }
}

[System.Serializable]
public class EHInputBindingRow : EHTableRow
{
    public string InputPath;
    public Sprite DefaultImage;
    public Sprite PlayStationImage;
    public string KeyDisplayName;

    public Sprite GetSpriteByType(EControllerType ControllerType)
    {
        if (ControllerType == EControllerType.PlayStation)
        {
            if (PlayStationImage != null)
            {
                return PlayStationImage;
            }
        }

        return DefaultImage;
    }
}