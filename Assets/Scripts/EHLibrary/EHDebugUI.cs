using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class EHDebugUI : MonoBehaviour
{
    public static EHDebugUI Instance
    {
        get
        {
            if (instance)
            {
                return instance;
            }
            instance = GameObject.FindObjectOfType<EHDebugUI>();
            return instance;
        }
    }
    private Text DebugText;
    private static EHDebugUI instance;
    private List<MessageNode> MessageNodes = new List<MessageNode>();

    #region monobehaviour methods
    private void Awake()
    {
        instance = this;
        DebugText = GetComponent<Text>();
        UpdateDebugMessageText();
    }

    private void FixedUpdate()
    {
        for (int i = MessageNodes.Count - 1; i >= 0; --i)
        {
            if (MessageNodes[i].SecondsRemaining < 0)
            {
                RemoveMessageAtIndex(i);
            }
            else
            {
                MessageNodes[i].SecondsRemaining -= Time.fixedDeltaTime;
            }
        }
    }
    #endregion monobehaviour methods

    public void PrintMessage(string Message, float Seconds = 0)
    {
        MessageNodes.Add(new MessageNode()
        {
            Message = Message,
            SecondsRemaining = Seconds
        });
        UpdateDebugMessageText();
    }

    private void UpdateDebugMessageText()
    {
        if (MessageNodes.Count <= 0)
        {
            DebugText.text = "";
            return;
        }
        string MessageString = "";
        for (int i = 0; i < MessageNodes.Count - 1; ++i)
        {
            MessageString += MessageNodes[i].Message + '\n';
        }
        MessageString += MessageNodes[MessageNodes.Count - 1].Message;
        DebugText.text = MessageString;
    }

    private void RemoveMessageAtIndex(int i)
    {
        MessageNodes.RemoveAt(i);
        UpdateDebugMessageText();
    }

    private class MessageNode
    {
        public string Message;
        public float SecondsRemaining;
    }

    public void ToggleDebugSetting(string Setting)
    {
        
    }

    public bool GetIsDebugSettingOn(string Setting)
    {
        return false;
    }

    public void UpdateToggledDebugSettings()
    {
        
    }
}
