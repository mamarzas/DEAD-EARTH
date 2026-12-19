using System;
using System.IO;
using UnityEngine;

[Serializable]
public sealed class AdventureSaveData
{
    public int schemaVersion = 1;
    public string lastScene = "Island";
    public float[] playerPosition = new float[3];
    public int storyChapter;
    public string[] completedQuestIds = Array.Empty<string>();
    public long savedAtUtcTicks;
}

public sealed class AdventureSaveSystem : MonoBehaviour
{
    const string FileName = "adventure-save.json";
    public static AdventureSaveSystem Instance { get; private set; }
    public AdventureSaveData Current { get; private set; } = new AdventureSaveData();
    public string SavePath => Path.Combine(Application.persistentDataPath, FileName);

    void Awake()
    {
        if (Instance && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        DontDestroyOnLoad(gameObject);
        Load();
    }

    public void CapturePlayer(Transform player, string sceneName)
    {
        if (!player) return;
        Vector3 p = player.position;
        Current.playerPosition = new[] { p.x, p.y, p.z };
        Current.lastScene = string.IsNullOrWhiteSpace(sceneName) ? "Island" : sceneName;
    }

    public Vector3 GetSavedPosition()
    {
        var p = Current.playerPosition;
        return p == null || p.Length != 3 ? Vector3.zero : new Vector3(p[0], p[1], p[2]);
    }

    public void Save()
    {
        try
        {
            Current.schemaVersion = 1;
            Current.savedAtUtcTicks = DateTime.UtcNow.Ticks;
            string temp = SavePath + ".tmp";
            File.WriteAllText(temp, JsonUtility.ToJson(Current, true));
            if (File.Exists(SavePath)) File.Delete(SavePath);
            File.Move(temp, SavePath);
        }
        catch (Exception e) { Debug.LogError("Save failed: " + e.Message); }
    }

    public void Load()
    {
        try
        {
            if (!File.Exists(SavePath)) { Current = new AdventureSaveData(); return; }
            Current = JsonUtility.FromJson<AdventureSaveData>(File.ReadAllText(SavePath))
                      ?? new AdventureSaveData();
            if (Current.playerPosition == null || Current.playerPosition.Length != 3)
                Current.playerPosition = new float[3];
            if (Current.completedQuestIds == null) Current.completedQuestIds = Array.Empty<string>();
        }
        catch (Exception e)
        {
            Debug.LogWarning("Save unreadable; defaults restored. " + e.Message);
            Current = new AdventureSaveData();
        }
    }

    public static void SaveCurrent()
    {
        if (Instance != null) Instance.Save();
    }

    public static void DeleteSave()
    {
        if (Instance != null)
        {
            try { if (File.Exists(Instance.SavePath)) File.Delete(Instance.SavePath); }
            catch (Exception e) { Debug.LogWarning("Save delete failed: " + e.Message); }
            Instance.Current = new AdventureSaveData();
        }
    }

    void OnApplicationPause(bool paused) { if (paused) Save(); }
    void OnApplicationQuit() => Save();
}
