using System.Collections.Generic;
using System.IO;
using UnityEngine;
using System.Runtime.Serialization.Formatters.Binary;
using System.Runtime.Serialization;
using System;

using EmptyHouseGames.ProjectHolo.Controllers;

namespace EmptyHouseGames.ProjectHolo.Managers
{
    public class EHLocalGameSaveManager : EHBaseGameManager
    {
        private const string SaveGameFileName = "ProjectHoloSave.dat";

        private static string SaveFilePath;

        private EHLocalSaveData LocalSaveData;

        #region override methods
        public override void Initialize()
        {
            SaveFilePath = Path.Combine(Application.persistentDataPath, SaveGameFileName);
            base.Initialize();
            if (!LoadSavedGameFile())
            {
                SaveGameFile();
            }
            EHGameInstance.Instance.OnGameClosedEvent += SaveGameFile;
        }
        #endregion override methods

        private bool LoadSavedGameFile()
        {
            FileStream fs = null;
            try
            {
                fs = new FileStream(SaveFilePath, FileMode.Open);
                BinaryFormatter formatter = new BinaryFormatter();
                LocalSaveData = (EHLocalSaveData) formatter.Deserialize(fs);
            }
            catch (SerializationException e)
            {
                Debug.LogError("Error deserializing save file: " + e);
            }
            catch (IOException e)
            {
                Debug.LogWarning("File Does Not Exist" + e);
            }
            finally
            {
                fs?.Close();
            }

            if (LocalSaveData == null)
            {
                LocalSaveData = new EHLocalSaveData();
                Debug.Log("Save File Was Empty, Generating New Local Save File");
            }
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

        [System.Serializable]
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
    
        #region save functions

        public void SaveCharacterSelection(FCharacterSelection characterSelection)
        {
        
        }
        #endregion save functions
    }

    [System.Serializable]
// Our character selection for online multiplayer. We will launch a multiplayer game with these stats
    public struct FCharacterSelection
    {
        public string CharacterId;
        public int CharacterColor;
    }

// Save data for our game replay
    [System.Serializable]
    public struct FGameReplay
    {
        public DateTime matchDateTime;
        public FPlayerReplayData PlayerOneReplayData;
        public FPlayerReplayData PlayerTwoReplayDate;
    }

    [System.Serializable]
    public struct FPlayerReplayData
    {
        public string PlayerName;
        public EHBaseController.EButtonInput[] PlayerInputs;
        public FCharacterSelection SelectionData;
    }
}