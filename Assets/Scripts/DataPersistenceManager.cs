using System.Collections.Generic;
using UnityEngine;
using System;
using System.Numerics;
using UnityEngine.SceneManagement;

public class DataPersistenceManager : MonoBehaviour
{
    private static DataPersistenceManager _instance;
    public static DataPersistenceManager Instance
    {
        get
        {
            if (_instance == null)
            {
                // Try to find an existing one in the scene
                _instance = FindFirstObjectByType<DataPersistenceManager>();
            }
            return _instance;
        }
    }

    const string fileName = "ryd";
    private bool useEncryption = true;

    private GameData gameData = new();
    private List<IDataPersistence> dataPersistenceObjects;
    private FileDataHandler dataHandler;
    public AdConsent adConsent;

    [SerializeField]
    private float timer = 0f;
    private readonly float interval = 90f; // Save time interval

    private bool notSinglePlayerScene = false;

    // If this is false, then don't save the game
    // Helps improve game data integrity
    //
    // Player might open game by accident then quickly close, which triggers an early save
    // The early save will use the default game data values rather than from their game data file
    private bool gameLoaded = false;

    private void Awake()
    {

        // Don't encrypt when using the editor, for debugging purposes
        if (Application.isEditor)
        {
            //useEncryption = false;
        }

        if (SceneManager.GetActiveScene().name.ToLower().Contains("co-op"))
        {
            notSinglePlayerScene = true;
        }

    }

    private void Start()
    {
        this.dataHandler = new FileDataHandler(Application.persistentDataPath, fileName, useEncryption);
        this.dataPersistenceObjects = FindAllDataPersistenceObjects();

        // Load saved data from file from a file handler
        CompareGameData(dataHandler.Load());

        if (adConsent)
        {
            adConsent.UpdatePlayerStatus(this.gameData.finishedTutorial);
            return;
        }
        LoadGame();
    }

    void Update()
    {
        timer += Time.deltaTime; // Increment the timer by the time passed since the last frame

        if (timer >= interval) // Check if the timer has reached the interval
        {
            SaveGame();
        }
    }

    public void NewGame()
    {
        this.gameData = new GameData();
    }

    public void LoadGame()
    {
        // If no file, create a new game
        if (this.gameData == null)
        {
            Debug.Log("No game data to load, creating new game");
            NewGame();
        }

        // initialize values to scripts that need it
        foreach (IDataPersistence dataPersistenceObj in dataPersistenceObjects)
        {
            try
            {
                dataPersistenceObj.LoadData(gameData);
            }
            catch (Exception error)
            {
                Debug.Log(error);
            }

            try
            {
                StartCoroutine(LoadingScreen.Instance.IncrementLoadedItems(gameObject));
            }
            catch
            {
            }
        }

        gameLoaded = true;
    }

    public void SaveGame(bool async = true)
    {
        timer = 0;

        if (dataPersistenceObjects == null || !gameLoaded)
        {
            return;
        }

        // Get data from scripts to save
        foreach (IDataPersistence dataPersistenceObj in dataPersistenceObjects)
        {
            if (dataPersistenceObj.ToString() == "null")
            {
                continue;
            }

            try
            {
                dataPersistenceObj.SaveData(ref gameData);
            }
            catch (Exception ex)
            {
                Debug.Log(ex);
            }
        }

        if (async)
        {
            // Save the data as a file
            _ = dataHandler.SaveAsync(gameData);
        }
        else
        {
            dataHandler.Save(gameData);
        }

        // Make sure game data is valid
        if (!dataHandler.gameDataValid)
        {
            return;
        }
    }

    public void DirectlyWriteSave()
    {
        dataHandler.Save(gameData);
    }

    public void ResetEntireGame() {
        this.gameData = new GameData
        {
            finishedTutorial = true
        };

        DirectlyWriteSave();
        
        SceneManager.LoadScene("Loading Screen");
    }   

    private void OnApplicationQuit()
    {
        SaveGame(false);
    }

    private void OnApplicationPause()
    {
        SaveGame(false);
    }

    private List<IDataPersistence> FindAllDataPersistenceObjects()
    {
        List<IDataPersistence> dataPersistenceObjects = new();

        // Find all root objects in the scene
        GameObject[] rootObjects = UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects();

        // Loop through all root objects and find inactive objects in the hierarchy
        foreach (GameObject rootObject in rootObjects)
        {
            FindDataPersistenceInHierarchy(rootObject, dataPersistenceObjects);
        }

        return dataPersistenceObjects;
    }

    private void FindDataPersistenceInHierarchy(GameObject obj, List<IDataPersistence> dataPersistenceObjects)
    {
        // Check for IDataPersistence component in this object
        IDataPersistence dataPersistence = obj.GetComponent<IDataPersistence>();
        if (dataPersistence != null)
        {
            dataPersistenceObjects.Add(dataPersistence);
        }

        // Recurse through all children, including inactive ones
        foreach (Transform child in obj.transform)
        {
            FindDataPersistenceInHierarchy(child.gameObject, dataPersistenceObjects);
        }
    }

    // For web saving only
    public string CreateJson()
    {
        return dataHandler.CreateJson(gameData, false);
    }

    public GameData ParseJson(string webData)
    {
        return dataHandler.ParseJson(webData, false);
    }

    public bool CompareGameData(GameData gameData)
    {
        // true = use new save (cloud save or something else)
        // false = use current save

        // Identify beta player accounts, we will reward them upon reload
        if (gameData.bp == 2)
        {
            this.gameData = gameData;
            return true;
        }

        // Keep one with lowest depth
        if (gameData.alltimeLowestDepth < this.gameData.alltimeLowestDepth)
        {
            this.gameData = gameData;
            return true;
        }
        if (gameData.alltimeLowestDepth > this.gameData.alltimeLowestDepth)
        {
            return false;
        }

        // Keep one with most XP if others are equal
        if (BigInteger.Parse(gameData.userXP) > BigInteger.Parse(this.gameData.userXP))
        {
            this.gameData = gameData;
            return true;
        }
        if (BigInteger.Parse(gameData.userXP) < BigInteger.Parse(this.gameData.userXP))
        {
            return false;
        }

        // Keep one with most gems if others are equal
        if (BigInteger.Parse(gameData.userGems) > BigInteger.Parse(this.gameData.userGems))
        {
            this.gameData = gameData;
            return true;
        }
        if (BigInteger.Parse(gameData.userGems) < BigInteger.Parse(this.gameData.userGems))
        {
            return false;
        }

        // Keep one with most cash if others are equal
        if (BigInteger.Parse(gameData.userCash) > BigInteger.Parse(this.gameData.userCash))
        {
            this.gameData = gameData;
            return true;
        }

        return false;
    }

    // Ideally, don't read game data from this, because it may not be synced with the real-time value. 
    // Access the script that holds this data directly
    public GameData GetGameData()
    {
        return this.gameData;
    }

    public ref GameData GetGameDataRef()
    {
        return ref this.gameData;
    }

    public string GetFileName()
    {
        return fileName;
    }

}