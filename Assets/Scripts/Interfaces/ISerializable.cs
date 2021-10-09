using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public interface ISerializable
{
    public EHStateHolder SaveStateHolder();
    public void LoadStateHolder(EHStateHolder ReloadState);
}
