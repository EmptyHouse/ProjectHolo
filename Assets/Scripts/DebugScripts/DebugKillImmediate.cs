using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class DebugKillImmediate : MonoBehaviour
{
    private void Awake()
    {
        Destroy(this.gameObject);
    }
}
