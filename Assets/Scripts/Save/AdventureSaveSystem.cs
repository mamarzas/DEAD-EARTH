using System;
using System.IO;
using UnityEngine;

[Serializable]
public sealed class AdventureSaveData
{
    public int schemaVersion = 1;
    public string lastScene = "Island";
    public float[] playerPosition = new float[3];
    public bool hasPlayerPosition;
    public string checkpointId = "";
    public bool hasCheckpoint;
    public string checkpointScene = "";
    public float[] checkpointPosition = new float[3];
    public int storyChapter;
    public int campaignChapter = 1;
    public string campaignMissionId = "01-01";
    public string[] campaignObjectiveIds = Array.Empty<string>();
    public string[] campaignChoiceIds = Array.Empty<string>();
    public string[] campaignRadioBeatIds = Array.Empty<string>();
    public string[] campaignDialogueBeatIds = Array.Empty<string>();
    public string[] campaignEvidenceIds = Array.Empty<string>();
    public int campaignEvidenceScore;
    public int campaignSquadTrust;
    public int campaignSurvivorsSaved;
    public bool campaignShadowRescued;
    public bool campaignStealthEvidence;
    public bool campaignEldraskiAlive = true;
    public int campaignCypherTrust;
    public string campaignEnding = string.Empty;
    public string[] completedQuestIds = Array.Empty<string>();
    public string[] discoveredTraceIds = Array.Empty<string>();
    public long savedAtUtcTicks;
}

public sealed class AdventureSaveSystem : MonoBehaviour
{
    const int CurrentSchemaVersion = 2;
    const string FileName = "adventure-save.json";
    const string BackupSuffix = ".bak";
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
        if (!IsFinite(p.x) || !IsFinite(p.y) || !IsFinite(p.z)) return;
        Current.playerPosition = new[] { p.x, p.y, p.z };
        Current.hasPlayerPosition = true;
        Current.lastScene = string.IsNullOrWhiteSpace(sceneName) ? "Island" : sceneName;
    }

    public void SetCheckpoint(Transform player, string sceneName, string stableId)
    {
        if (!player || string.IsNullOrWhiteSpace(stableId)) return;
        Vector3 position = player.position;
        if (!IsFinite(position.x) || !IsFinite(position.y) || !IsFinite(position.z)) return;
        CapturePlayer(player, sceneName);
        Current.checkpointId = stableId;
        Current.hasCheckpoint = true;
        Current.checkpointScene = string.IsNullOrWhiteSpace(sceneName) ? "Island" : sceneName;
        Current.checkpointPosition = new[] { position.x, position.y, position.z };
    }

    public Vector3 GetCheckpointPosition()
    {
        float[] p = Current.checkpointPosition;
        if (!Current.hasCheckpoint || p == null || p.Length != 3 ||
            !IsFinite(p[0]) || !IsFinite(p[1]) || !IsFinite(p[2]))
            return Vector3.zero;
        return new Vector3(p[0], p[1], p[2]);
    }

    public bool HasDiscoveredTrace(string traceId)
    {
        if (string.IsNullOrWhiteSpace(traceId) || Current.discoveredTraceIds == null) return false;
        for (int i = 0; i < Current.discoveredTraceIds.Length; i++)
            if (Current.discoveredTraceIds[i] == traceId) return true;
        return false;
    }

    public bool TryDiscoverTrace(string traceId)
    {
        if (string.IsNullOrWhiteSpace(traceId) || HasDiscoveredTrace(traceId)) return false;
        string[] oldIds = Current.discoveredTraceIds ?? Array.Empty<string>();
        string[] updated = new string[oldIds.Length + 1];
        Array.Copy(oldIds, updated, oldIds.Length);
        updated[updated.Length - 1] = traceId;
        Current.discoveredTraceIds = updated;
        return true;
    }

    public Vector3 GetSavedPosition()
    {
        float[] p = Current.playerPosition;
        if (!Current.hasPlayerPosition || p == null || p.Length != 3 ||
            !IsFinite(p[0]) || !IsFinite(p[1]) || !IsFinite(p[2]))
            return Vector3.zero;
        return new Vector3(p[0], p[1], p[2]);
    }

    public void Save()
    {
        string temp = SavePath + ".tmp";
        string backup = SavePath + BackupSuffix;
        try
        {
            Current.schemaVersion = CurrentSchemaVersion;
            Current.savedAtUtcTicks = DateTime.UtcNow.Ticks;
            File.WriteAllText(temp, JsonUtility.ToJson(Current, true));

            if (!File.Exists(SavePath))
            {
                File.Move(temp, SavePath);
                return;
            }

            try
            {
                if (File.Exists(backup)) File.Delete(backup);
                File.Replace(temp, SavePath, backup);
            }
            catch (PlatformNotSupportedException) { ReplaceWithRollback(temp, backup); }
            catch (NotSupportedException) { ReplaceWithRollback(temp, backup); }
        }
        catch (Exception e)
        {
            Debug.LogError("Save failed; previous save was preserved where possible. " + e.Message);
            try { if (File.Exists(temp)) File.Delete(temp); } catch { }
        }
    }

    void ReplaceWithRollback(string temp, string backup)
    {
        if (File.Exists(backup)) File.Delete(backup);
        File.Copy(SavePath, backup);
        File.Delete(SavePath);
        try { File.Move(temp, SavePath); }
        catch
        {
            if (!File.Exists(SavePath) && File.Exists(backup)) File.Copy(backup, SavePath);
            throw;
        }
    }

    public void Load()
    {
        if (TryLoadFile(SavePath)) return;
        if (TryLoadFile(SavePath + BackupSuffix))
        {
            Debug.LogWarning("Primary save was unavailable; restored data from backup.");
            return;
        }
        Current = new AdventureSaveData();
    }

    bool TryLoadFile(string path)
    {
        try
        {
            if (!File.Exists(path)) return false;
            AdventureSaveData loaded = JsonUtility.FromJson<AdventureSaveData>(File.ReadAllText(path));
            if (loaded == null || loaded.schemaVersion < 1 ||
                loaded.schemaVersion > CurrentSchemaVersion) return false;
            if (loaded.playerPosition == null || loaded.playerPosition.Length != 3)
                loaded.playerPosition = new float[3];
            if (loaded.completedQuestIds == null) loaded.completedQuestIds = Array.Empty<string>();
            if (loaded.campaignChapter < 1) loaded.campaignChapter = Mathf.Max(1, loaded.storyChapter);
            if (string.IsNullOrEmpty(loaded.campaignMissionId)) loaded.campaignMissionId = "01-01";
            if (loaded.campaignObjectiveIds == null) loaded.campaignObjectiveIds = Array.Empty<string>();
            if (loaded.campaignChoiceIds == null) loaded.campaignChoiceIds = Array.Empty<string>();
            if (loaded.campaignRadioBeatIds == null) loaded.campaignRadioBeatIds = Array.Empty<string>();
            if (loaded.campaignDialogueBeatIds == null) loaded.campaignDialogueBeatIds = Array.Empty<string>();
            if (loaded.campaignEvidenceIds == null) loaded.campaignEvidenceIds = Array.Empty<string>();
            if (loaded.campaignEnding == null) loaded.campaignEnding = string.Empty;
            if (loaded.discoveredTraceIds == null) loaded.discoveredTraceIds = Array.Empty<string>();
            if (loaded.lastScene == null) loaded.lastScene = "Island";
            if (loaded.checkpointId == null) loaded.checkpointId = string.Empty;
            if (loaded.checkpointScene == null) loaded.checkpointScene = string.Empty;
            if (loaded.checkpointPosition == null || loaded.checkpointPosition.Length != 3)
                loaded.checkpointPosition = new float[3];
            if (loaded.hasPlayerPosition &&
                (!IsFinite(loaded.playerPosition[0]) || !IsFinite(loaded.playerPosition[1]) ||
                 !IsFinite(loaded.playerPosition[2])))
            {
                loaded.hasPlayerPosition = false;
                loaded.playerPosition = new float[3];
            }
            if (loaded.hasCheckpoint &&
                (!IsFinite(loaded.checkpointPosition[0]) || !IsFinite(loaded.checkpointPosition[1]) ||
                 !IsFinite(loaded.checkpointPosition[2]) || string.IsNullOrWhiteSpace(loaded.checkpointScene)))
            {
                loaded.hasCheckpoint = false;
                loaded.checkpointId = string.Empty;
                loaded.checkpointPosition = new float[3];
            }
            Current = loaded;
            return true;
        }
        catch (Exception e)
        {
            Debug.LogWarning("Save file could not be read: " + e.Message);
            return false;
        }
    }

    public static void SaveCurrent()
    {
        if (Instance != null) Instance.Save();
    }

    public static bool DeleteSave()
    {
        if (Instance == null) return false;
        string[] paths = { Instance.SavePath, Instance.SavePath + BackupSuffix, Instance.SavePath + ".tmp" };
        bool allDeleted = true;
        for (int i = 0; i < paths.Length; i++)
        {
            try { if (File.Exists(paths[i])) File.Delete(paths[i]); }
            catch (Exception e)
            {
                allDeleted = false;
                Debug.LogWarning("Save cleanup failed for " + paths[i] + ": " + e.Message);
            }
        }
        if (allDeleted) Instance.Current = new AdventureSaveData();
        else Debug.LogError("New game requested, but one or more old save files could not be removed.");
        return allDeleted;
    }

    void OnApplicationPause(bool paused) { if (paused) Save(); }
    void OnApplicationQuit() => Save();

    static bool IsFinite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }
}
