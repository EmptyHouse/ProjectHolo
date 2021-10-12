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
    byte[] LastSavedGameState;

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
        SaveGameState();
        ReloadLastSavedGameState();
    }

    public void SaveGameState()
    {
        EHStateHolder[] stateHolderList = new EHStateHolder[SerializedObjectList.Count];
        for (int i = 0; i < SerializedObjectList.Count; ++i)
        {
            stateHolderList[i] = SerializedObjectList[i].SaveStateHolder();
        }
        BinaryFormatter bf = new BinaryFormatter();
        MemoryStream ms = new MemoryStream();
        bf.Serialize(ms, stateHolderList);
        LastSavedGameState = ms.ToArray();
        ms.Close();
    }

    public void ReloadLastSavedGameState()
    {
        BinaryFormatter bf = new BinaryFormatter();
        MemoryStream ms = new MemoryStream(LastSavedGameState);
        EHStateHolder[] stateHolderList = (EHStateHolder[])bf.Deserialize(ms);
        for (int i = 0; i < stateHolderList.Length; ++i)
        {
            SerializedObjectList[i].LoadStateHolder(stateHolderList[i]);
        }
    }
}

[System.Serializable]
public class EHStateHolder
{
    public bool IsActive;
}