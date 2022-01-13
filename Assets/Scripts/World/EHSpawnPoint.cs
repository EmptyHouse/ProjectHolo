using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class EHSpawnPoint : MonoBehaviour
{
    public int PlayerControllerId;
    public bool IsFacingLeft;

    #region monobehaivour methods
    private void OnDrawGizmos()
    {
        EHDebug.DebugDrawFlag(transform.position, IsFacingLeft);
    }
    #endregion monobehaviour methods
}
