using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using System.Runtime.Serialization.Formatters.Binary;
using System.Diagnostics;
using System.Reflection;
using System.IO;
using Newtonsoft.Json;

/// <summary>
/// This script will keep track of all objects that need to be serialized for rollback
/// </summary>
public class EHGameSerializationManager : EHBaseGameManager
{
    private List<ISerializable> ISerializableObjects = new List<ISerializable>();
    private EHGameState CachedGameState;

    public override void Initialize(EHMainGameOverseer Overseer)
    {
        base.Initialize(Overseer);
        ISerializableObjects.Add(Overseer.GameState);
        CachedGameState = Overseer.GameState;
        CacheGameProperties();
        SaveGameState();
    }

    public void CacheGameProperties()
    {
        
    }

    public void SaveGameState()
    {
        Dictionary<string, string> jsonDictionary = new Dictionary<string, string>();
        foreach (ISerializable serializedObj in ISerializableObjects)
        {
            foreach (FieldInfo fInfo in serializedObj.GetType().GetFields())
            {
                UnityEngine.Debug.Log(fInfo.Name);
                if (fInfo.GetCustomAttributes(typeof(Replicate), false).Length > 0)
                {
                    jsonDictionary.Add(fInfo.Name, JsonConvert.SerializeObject(fInfo.GetValue(serializedObj)));
                }
            }
        }
        
        UnityEngine.Debug.Log(JsonConvert.SerializeObject(jsonDictionary));

    }

    private static byte[] ConvertToByteArray(object obj)
    {
        BinaryFormatter bf = new BinaryFormatter();
        using (var stream = new MemoryStream())
        {
            bf.Serialize(stream, obj);
            stream.Seek(5, SeekOrigin.Begin);
            return stream.ToArray();
        }
    }

    public void ReloadGameState()
    {

    }

    private static void DebugPrintBufferArr(byte[] buffer)
    {
        string bufferString = "[";
        for (int i = 0; i < buffer.Length - 1; ++i)
        {
            bufferString += buffer[i] + ",";
        }
        if (buffer.Length >= 1)
        {
            bufferString += buffer[buffer.Length - 1];
        }
        bufferString += "]";
        UnityEngine.Debug.Log(bufferString);
    }
}

[System.AttributeUsage(System.AttributeTargets.Field)]
public class Replicate : System.Attribute
{

}