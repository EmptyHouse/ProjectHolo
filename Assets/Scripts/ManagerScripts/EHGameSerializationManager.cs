using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using System.Runtime.Serialization.Formatters.Binary;
using System.Reflection;
using System.IO;
using Newtonsoft.Json;

/// <summary>
/// This script will keep track of all objects that need to be serialized for rollback
/// </summary>
public class EHGameSerializationManager : EHBaseGameManager
{
    List<ISerializable> SerializedObjectList = new List<ISerializable>();

    public override void Initialize(EHMainGameOverseer Overseer)
    {
        base.Initialize(Overseer);
        MonoBehaviour[] allGameObjects = GameObject.FindObjectsOfType<MonoBehaviour>();
        foreach (MonoBehaviour monoObj in allGameObjects)
        {
            if (monoObj is ISerializable)
            {
                SerializedObjectList.Add((ISerializable)monoObj);
            }
        }
    }

    public void SaveGameState()
    {
        EHStateHolder[] stateHolderList = new EHStateHolder[SerializedObjectList.Count];
        for (int i = 0; i < SerializedObjectList.Count; ++i)
        {
            stateHolderList[i] = SerializedObjectList[i].SaveStateHolder();
        }
    }

    public void ReloadLastSavedGameState()
    {

    }
}

[System.Serializable]
public class EHStateHolder
{

}