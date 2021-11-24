using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public abstract class EHSelectableUI : MonoBehaviour
{
    public abstract void OnSelected();
    public abstract void OnDeselected();
    public abstract void OnPressed();
}
