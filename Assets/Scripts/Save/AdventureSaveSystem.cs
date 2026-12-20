using System;
using System.IO;
using UnityEngine;

[Serializable]
public sealed class AdventureSaveData
{
    public int schemaVersion = 1;
    public string lastScene = "Chapter01";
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
    public string[] campaignOptionAIds = Array.Empty<string>();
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
    public bool hasLoadout, rifleEquipped, medicalUsed;
    public float vitality;
    public int rifleClip, rifleReserve, pistolClip, pistolReserve;
    public float yaw, pitch = 8f, smokeSeconds;
    public int[] checkpointAmmo = Array.Empty<int>();
    public bool checkpointRifle;
    public float checkpointYaw, checkpointPitch = 8f, checkpointSmoke;
    public string[] clearedPatrolIds = Array.Empty<string>();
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
    public bool NewerSavePresent { get; private set; }
    public bool WriteFailed { get; private set; }
    public bool CanContinue => !NewerSavePresent && (Current.savedAtUtcTicks > 0 || Current.hasPlayerPosition);
    bool usingBackup;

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
        Current.lastScene = string.IsNullOrWhiteSpace(sceneName) ? "Chapter01" : sceneName;
    }

    public void SetCheckpoint(Transform player, string sceneName, string stableId)
    {
        if (!player || string.IsNullOrWhiteSpace(stableId)) return;
        Vector3 position = player.position;
        if (!IsFinite(position.x) || !IsFinite(position.y) || !IsFinite(position.z)) return;
        CapturePlayer(player, sceneName);
        Current.checkpointId = stableId;
        Current.hasCheckpoint = true;
        Current.checkpointScene = Current.lastScene;
        Current.checkpointPosition = new[] { position.x, position.y, position.z };
        Current.checkpointRifle=Current.rifleEquipped;
        Current.checkpointYaw=Current.yaw;Current.checkpointPitch=Current.pitch;
        Current.checkpointSmoke=Current.smokeSeconds;
        Current.checkpointAmmo=Current.hasLoadout?new[]{Current.rifleClip,Current.rifleReserve,Current.pistolClip,Current.pistolReserve}:Array.Empty<int>();
    }

    public void RestoreCheckpoint()
    {
        Current.vitality=100;
        if(!Current.hasCheckpoint)return;
        Current.playerPosition=(float[])Current.checkpointPosition.Clone();
        Current.hasPlayerPosition=true;Current.lastScene=Current.checkpointScene;
        Current.yaw=Current.checkpointYaw;Current.pitch=Current.checkpointPitch;
        Current.smokeSeconds=Current.checkpointSmoke;
        var ammo=Current.checkpointAmmo;
        if(ammo==null||ammo.Length!=4)return;
        Current.rifleEquipped=Current.checkpointRifle;
        Current.rifleClip=ammo[0];Current.rifleReserve=ammo[1];Current.pistolClip=ammo[2];Current.pistolReserve=ammo[3];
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
        if (NewerSavePresent) return;
        WriteFailed=false;
        string temp = SavePath + ".tmp";
        string backup = SavePath + BackupSuffix;
        try
        {
            Current.schemaVersion = CurrentSchemaVersion;
            Current.savedAtUtcTicks = DateTime.UtcNow.Ticks;
            using (var file = new FileStream(temp, FileMode.Create, FileAccess.Write, FileShare.None))
            {
                var bytes = System.Text.Encoding.UTF8.GetBytes(JsonUtility.ToJson(Current, true));
                file.Write(bytes, 0, bytes.Length);
                file.Flush(true);
            }

            // Never rotate a known corrupt primary over the only good backup.
            if (usingBackup && File.Exists(SavePath)) File.Delete(SavePath);

            if (!File.Exists(SavePath))
            {
                File.Move(temp, SavePath);
                usingBackup = false;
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
            WriteFailed=true;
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
        NewerSavePresent = false;
        usingBackup = false;
        // A previous version may be newer than this build even when the primary loads.
        var backup = SavePath+BackupSuffix;
        try
        {
            if(File.Exists(backup))
            {
                var envelope=JsonUtility.FromJson<Envelope>(File.ReadAllText(backup));
                if(envelope!=null && envelope.schemaVersion>CurrentSchemaVersion)
                {
                    NewerSavePresent=true;return;
                }
            }
        }
        catch(ArgumentException){ /* A malformed backup is not a reason to reject a valid primary. */ }
        catch(IOException ex){Debug.LogWarning("Backup could not be inspected. "+ex.Message);}
        if (TryLoadFile(SavePath)) return;
        if (!NewerSavePresent && TryLoadFile(SavePath + BackupSuffix))
        {
            usingBackup = true;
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
            string json = File.ReadAllText(path);
            var version = JsonUtility.FromJson<Envelope>(json);
            if (version != null && version.schemaVersion > CurrentSchemaVersion)
            {
                NewerSavePresent = true;
                return false;
            }
            AdventureSaveData loaded;
            if (!TryDecode(json, out loaded)) return false;
            Current = loaded;
            return true;
        }
        catch (Exception e)
        {
            Debug.LogWarning("Save file could not be read: " + e.Message);
            return false;
        }
    }

    [Serializable] sealed class Envelope { public int schemaVersion = 0; }

    public static bool TryDecode(string json, out AdventureSaveData loaded)
    {
        loaded = null;
        if (string.IsNullOrWhiteSpace(json)) return false;
        try
        {
            var version = JsonUtility.FromJson<Envelope>(json);
            if (version == null || version.schemaVersion < 1 || version.schemaVersion > CurrentSchemaVersion) return false;
            loaded = new AdventureSaveData();
            JsonUtility.FromJsonOverwrite(json, loaded);
            if (loaded.playerPosition == null || loaded.playerPosition.Length != 3)
            {
                loaded.hasPlayerPosition = false;
                loaded.playerPosition = new float[3];
            }
            if (loaded.completedQuestIds == null) loaded.completedQuestIds = Array.Empty<string>();
            if (loaded.campaignChapter < 1) loaded.campaignChapter = Mathf.Max(1, loaded.storyChapter);
            if (string.IsNullOrEmpty(loaded.campaignMissionId)) loaded.campaignMissionId = "01-01";
            if (loaded.campaignObjectiveIds == null) loaded.campaignObjectiveIds = Array.Empty<string>();
            if (loaded.campaignChoiceIds == null) loaded.campaignChoiceIds = Array.Empty<string>();
            if (loaded.campaignOptionAIds == null) loaded.campaignOptionAIds = Array.Empty<string>();
            if (loaded.clearedPatrolIds == null) loaded.clearedPatrolIds = Array.Empty<string>();
            if (loaded.campaignRadioBeatIds == null) loaded.campaignRadioBeatIds = Array.Empty<string>();
            if (loaded.campaignDialogueBeatIds == null) loaded.campaignDialogueBeatIds = Array.Empty<string>();
            if (loaded.campaignEvidenceIds == null) loaded.campaignEvidenceIds = Array.Empty<string>();
            if (loaded.campaignEnding == null) loaded.campaignEnding = string.Empty;
            if (loaded.discoveredTraceIds == null) loaded.discoveredTraceIds = Array.Empty<string>();
            if (string.IsNullOrWhiteSpace(loaded.lastScene) || loaded.lastScene == "Island") loaded.lastScene = "Chapter01";
            if (loaded.checkpointId == null) loaded.checkpointId = string.Empty;
            if (loaded.checkpointScene == null) loaded.checkpointScene = string.Empty;
            if (loaded.checkpointScene == "Island") loaded.checkpointScene = "Chapter01";
            if (loaded.checkpointPosition == null || loaded.checkpointPosition.Length != 3)
            {
                loaded.hasCheckpoint = false;
                loaded.checkpointPosition = new float[3];
            }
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
            if (!IsFinite(loaded.vitality) || loaded.vitality <= 0) loaded.vitality = 100;
            if (loaded.lastScene=="Chapter01"&&loaded.hasPlayerPosition&&!InChapter(loaded.playerPosition)) loaded.hasPlayerPosition=false;
            if (loaded.checkpointScene=="Chapter01"&&loaded.hasCheckpoint&&!InChapter(loaded.checkpointPosition))loaded.hasCheckpoint=false;
            if(!IsFinite(loaded.yaw))loaded.yaw=0;
            if(!IsFinite(loaded.pitch))loaded.pitch=8;
            if(!IsFinite(loaded.checkpointPitch))loaded.checkpointPitch=8;
            if(!IsFinite(loaded.checkpointYaw))loaded.checkpointYaw=0;
            loaded.smokeSeconds=IsFinite(loaded.smokeSeconds)?Mathf.Clamp(loaded.smokeSeconds,0,15):0;
            loaded.checkpointSmoke=IsFinite(loaded.checkpointSmoke)?Mathf.Clamp(loaded.checkpointSmoke,0,15):0;
            var mission=DeadEarth.Story.CampaignDirector.FindMission(loaded.campaignMissionId);
            if(mission==null || loaded.campaignObjectiveIds.Length>mission.objectiveIds.Length)return false;
            loaded.campaignChapter=mission.chapter;
            foreach(var id in loaded.campaignObjectiveIds)if(Array.IndexOf(mission.objectiveIds,id)<0)return false;
            foreach(var id in loaded.campaignChoiceIds)if(DeadEarth.Story.CampaignDirector.FindChoice(id)==null)return false;
            foreach(var id in loaded.campaignOptionAIds)if(Array.IndexOf(loaded.campaignChoiceIds,id)<0)return false;
            if(loaded.hasLoadout && (loaded.pistolClip<0||loaded.rifleClip<0||loaded.pistolReserve<0||loaded.rifleReserve<0))return false;
            if(loaded.checkpointAmmo==null||loaded.checkpointAmmo.Length!=4||Array.Exists(loaded.checkpointAmmo,n=>n<0||n>9999))
                loaded.checkpointAmmo=Array.Empty<int>();
            loaded.schemaVersion = CurrentSchemaVersion;
            return true;
        }
        catch (ArgumentException)
        {
            loaded = null;
            return false;
        }
    }

    static bool InChapter(float[] p)=>p[0]>=-18&&p[0]<=18&&p[1]>=-1&&p[1]<=10&&p[2]>=-5&&p[2]<=283;

    public static void SaveCurrent()
    {
        if (Instance != null) Instance.Save();
    }

    public static bool DeleteSave()
    {
        if (Instance == null || Instance.NewerSavePresent) return false;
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

    static bool IsFinite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }
}
