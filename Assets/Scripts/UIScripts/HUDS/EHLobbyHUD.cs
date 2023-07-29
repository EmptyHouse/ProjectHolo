using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class EHLobbyHUD : EHBaseHUD
{
    [SerializeField]
    private TMP_Text VersionText;

    protected override void Awake()
    {
        base.Awake();
        VersionText.text = string.Format("Ver. {0}", Application.version);
    }
}
