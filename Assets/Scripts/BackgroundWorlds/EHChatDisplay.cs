using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

public class EHChatDisplay : MonoBehaviour
{
    [SerializeField] private EHChatDisplayNode Node;
    [SerializeField] private float MinTimeWait = .2f;
    [SerializeField] private float MaxTimeWait = 3f;
    [SerializeField] private float ChatSpacing = 0.3f;
    [SerializeField] private int ChatNodeCount = 6;
    private EHChatDisplayNode[] Nodes;
    private float TimeToWait;
    private int CurrentIndex = 0;

    private void Awake()
    {
        InitializeChat();
    }

    private void Update()
    {
        TimeToWait -= Time.deltaTime;
        if (TimeToWait < 0)
        {
            UpdateChat();
        }
    }

    private void InitializeChat()
    {
        Nodes = new EHChatDisplayNode[ChatNodeCount];
        Nodes[0] = Node;
        for (int i = 1; i < Nodes.Length; ++i)
        {
            Nodes[i] = Instantiate(Node, this.transform);
        }

        foreach (EHChatDisplayNode DisplayNode in Nodes)
        {
            DisplayNode.GenerateRandomText();
        }
        UpdateChat();
    }

    private void UpdateChat()
    {
        Nodes[CurrentIndex].GenerateRandomText();
        CurrentIndex = (CurrentIndex + 1) % Nodes.Length;
        
        for (int i = 0; i < Nodes.Length; ++i)
        {
            Nodes[(i + CurrentIndex) % Nodes.Length].transform.localPosition = new Vector3(0, -i * ChatSpacing, 0);
        }
        
        TimeToWait += Random.Range(MinTimeWait, MaxTimeWait);
    }
}
