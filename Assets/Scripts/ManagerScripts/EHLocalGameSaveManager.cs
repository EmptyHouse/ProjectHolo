using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using System.Runtime.Serialization.Formatters.Binary;
using System.Runtime.Serialization;
using System;

public class EHLocalGameSaveManager : EHBaseGameManager
{
    private const string CompanyName = "EmptyHouseGames";
    private const string ProjectGameName = "ProjectHolo";
    private const string SaveGameFileName = "ProjectHoloSave.dat";

    public readonly string SaveFilePath = Path.Combine(Application.persistentDataPath, CompanyName, ProjectGameName, SaveGameFileName);

    private EHLocalSaveData LocalSaveData;

    #region override methods
    public override void Initialize(EHGameConfig gameConfig)
    {
        base.Initialize(gameConfig);
        LoadSavedGameFile();
        EHGameInstance.Instance.OnGameClosedEvent += SaveGameFile;
    }
    #endregion override methods

    private bool LoadSavedGameFile()
    {
        FileStream fs = new FileStream(SaveFilePath, FileMode.Open);
        try
        {
            BinaryFormatter formatter = new BinaryFormatter();
            LocalSaveData = (EHLocalSaveData)formatter.Deserialize(fs);
        }
        catch (SerializationException e)
        {
            Debug.LogError("Error deserializing save file: " + e);
        }
        fs.Close();
        return false;
    }

    public void SaveGameFile()
    {
        FileStream fs = new FileStream(SaveFilePath, FileMode.Create);
        BinaryFormatter formatter = new BinaryFormatter();
        try
        {
            formatter.Serialize(fs, LocalSaveData);
        }
        catch(SerializationException e)
        {
            Debug.LogError("Error serializing save file: " + e);
        }
        fs.Close();
    }

    #region getter methods
    public bool GetCharacterSelection(ref FCharacterSelection outCharacterSelection)
    {
        if (LocalSaveData == null) return false;
        outCharacterSelection = LocalSaveData.CharacterSelection;
        return true;
    }

    public void AddReplayData(FGameReplay GameReplay)
    {
        LocalSaveData.GameReplayList.Add(GameReplay);
        while (LocalSaveData.GameReplayList.Count > EHLocalSaveData.MAX_REPLAYS)
        {
            LocalSaveData.GameReplayList.RemoveAt(0);
        }
    }

    public List<FGameReplay> GetAllGameReplays()
    {
        return LocalSaveData.GameReplayList;
    }
    #endregion getter methods

    // Our local save file data
    private class EHLocalSaveData
    {

        public const int MAX_REPLAYS = 200;

        // Set our default character selection data
        public FCharacterSelection CharacterSelection = new FCharacterSelection()
        {
            CharacterId = "labrys",
            CharacterColor = 0
        };

        public List<FGameReplay> GameReplayList = new List<FGameReplay>();
    }
}

// Our character selection for online multiplayer. We will launch a multiplayer game with these stats
public struct FCharacterSelection
{
    public string CharacterId;
    public int CharacterColor;
}

// Save data for our game replay
public struct FGameReplay
{
    public DateTime matchDateTime;
    public FPlayerReplayData PlayerOneReplayData;
    public FPlayerReplayData PlayerTwoReplayDate;
}


public struct FPlayerReplayData
{
    public string PlayerName;
    public List<ushort> PlayerInputs;
    public FCharacterSelection SelectionData;
}
