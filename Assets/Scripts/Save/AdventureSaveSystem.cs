using System;
using System.IO;
using System.Collections;
using System.Threading.Tasks;
using UnityEngine;
using DeadEarth.World;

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
    public WorldMemorySaveData worldMemory = WorldMemoryLedger.CreateEmpty();
    public WorldConsequenceSaveData worldConsequences = new WorldConsequenceSaveData();
    public string[] completedCampaignMissionIds = Array.Empty<string>();
    public string[] unlockedWeaponIds = new[] { "K9" };
    public string selectedPrimaryWeaponId = "AR4";
    public bool hasLoadout, rifleEquipped, medicalUsed;
    public float vitality;
    public int rifleClip, rifleReserve, pistolClip, pistolReserve;
    public string[] clearedPatrolIds = Array.Empty<string>();
    public string[] inventoryItemIds = Array.Empty<string>();
    public int[] inventoryQuantities = Array.Empty<int>();
    public bool hasSurvivalState;
    public float survivalHydration = 100f;
    public float survivalNutrition = 100f;
    public float survivalFatigue;
    public float survivalStress;
    public string[] collectedWorldLootIds = Array.Empty<string>();
    public string[] completedWorldActionIds = Array.Empty<string>();
    public long savedAtUtcTicks;
    public int campaignWorldScaleRevision;
}

public sealed class AdventureSaveSystem : MonoBehaviour
{
    const int CurrentSchemaVersion = 6;
    const string FileName = "adventure-save.json";
    const string BackupSuffix = ".bak";
    public static AdventureSaveSystem Instance { get; private set; }
    public AdventureSaveData Current { get; private set; } = new AdventureSaveData();
    public string SavePath => Path.Combine(Application.persistentDataPath, FileName);
    public bool NewerSavePresent { get; private set; }
    public bool CanContinue => !NewerSavePresent && (Current.savedAtUtcTicks > 0 || Current.hasPlayerPosition);
    bool usingBackup;
    bool applicationPaused;
    Coroutine pendingSaveRoutine;
    Task pendingSaveWrite = Task.CompletedTask;
    bool hasPendingSaveWrite;
    bool lastSaveFileWriteSucceeded;
    bool saveDirty;
    long saveRevision;
    long latestQueuedSaveRevision;
    readonly object saveWriteErrorGate = new object();
    string pendingSaveWriteError;

    void Awake()
    {
        if (Instance && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        DontDestroyOnLoad(gameObject);
        Load();
        if (GetComponent<WorldConsequenceRuntime>() == null)
            gameObject.AddComponent<WorldConsequenceRuntime>();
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

        // Campaign discovery remains authoritative. The world-memory observation is an
        // optional, bounded projection and must never block the player's story progress.
        if (Current.worldMemory == null)
            Current.worldMemory = WorldMemoryLedger.CreateEmpty();

        bool observationAdded;
        string memoryError;
        int chapter = Mathf.Max(1, Current.campaignChapter);
        string memoryRegionId = chapter == 1 ? "redbay" : "chapter-" + chapter.ToString("00");
        if (!WorldMemoryLedger.TryRecordPlayerTraceObservation(
                Current.worldMemory, traceId, memoryRegionId, string.Empty, "echo-interaction",
                out observationAdded, out memoryError) && !string.IsNullOrEmpty(memoryError))
        {
            Debug.LogWarning("World-memory observation was not recorded; trace discovery is retained. " + memoryError);
        }

        string[] oldIds = Current.discoveredTraceIds ?? Array.Empty<string>();
        string[] updated = new string[oldIds.Length + 1];
        Array.Copy(oldIds, updated, oldIds.Length);
        updated[updated.Length - 1] = traceId;
        Current.discoveredTraceIds = updated;
        return true;
    }

    public bool HasCollectedWorldLoot(string pickupId)
    {
        if (string.IsNullOrWhiteSpace(pickupId) || Current.collectedWorldLootIds == null)
            return false;

        for (int i = 0; i < Current.collectedWorldLootIds.Length; i++)
            if (Current.collectedWorldLootIds[i] == pickupId) return true;

        return false;
    }

    public bool TryCollectWorldLoot(string pickupId)
    {
        if (string.IsNullOrWhiteSpace(pickupId) || HasCollectedWorldLoot(pickupId))
            return false;

        string[] oldIds = Current.collectedWorldLootIds ?? Array.Empty<string>();
        string[] updated = new string[oldIds.Length + 1];
        Array.Copy(oldIds, updated, oldIds.Length);
        updated[updated.Length - 1] = pickupId;
        Current.collectedWorldLootIds = updated;
        return true;
    }

    public bool HasCompletedWorldAction(string actionId)
    {
        return !string.IsNullOrWhiteSpace(actionId) && Current.completedWorldActionIds != null &&
            Array.IndexOf(Current.completedWorldActionIds, actionId) >= 0;
    }

    public bool TryCompleteWorldAction(string actionId)
    {
        if (string.IsNullOrWhiteSpace(actionId) || actionId.Length > 80 ||
            HasCompletedWorldAction(actionId) || Current.completedWorldActionIds == null ||
            Current.completedWorldActionIds.Length >= 256)
            return false;

        for (int i = 0; i < actionId.Length; i++)
        {
            char c = actionId[i];
            if (!((c >= 'a' && c <= 'z') || (c >= 'A' && c <= 'Z') ||
                  (c >= '0' && c <= '9') || c == '.' || c == '_' || c == '-'))
                return false;
        }

        string[] updated = new string[Current.completedWorldActionIds.Length + 1];
        Array.Copy(Current.completedWorldActionIds, updated, Current.completedWorldActionIds.Length);
        updated[updated.Length - 1] = actionId;
        Current.completedWorldActionIds = updated;
        return true;
    }

    public bool RemoveCollectedWorldLoot(string pickupId)
    {
        if (string.IsNullOrWhiteSpace(pickupId) || Current.collectedWorldLootIds == null)
            return false;

        int index = Array.IndexOf(Current.collectedWorldLootIds, pickupId);
        if (index < 0) return false;

        string[] updated = new string[Current.collectedWorldLootIds.Length - 1];
        if (index > 0)
            Array.Copy(Current.collectedWorldLootIds, 0, updated, 0, index);
        if (index < Current.collectedWorldLootIds.Length - 1)
            Array.Copy(Current.collectedWorldLootIds, index + 1, updated, index,
                Current.collectedWorldLootIds.Length - index - 1);

        Current.collectedWorldLootIds = updated;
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

        saveDirty = true;
        saveRevision++;

        if (!Application.isPlaying || !isActiveAndEnabled || applicationPaused)
        {
            FlushPendingSave();
            return;
        }

        // Coalesce mission, inventory, objective and survival updates. Realtime keeps
        // the debounce alive while Pause/Settings has frozen scaled gameplay time.
        CancelPendingSaveRoutine();
        pendingSaveRoutine = StartCoroutine(SaveAfterRealtimeDebounce());
    }

    IEnumerator SaveAfterRealtimeDebounce()
    {
        yield return new WaitForSecondsRealtime(0.65f);
        pendingSaveRoutine = null;
        QueueSaveSnapshot();
    }

    void CancelPendingSaveRoutine()
    {
        if (pendingSaveRoutine == null) return;
        StopCoroutine(pendingSaveRoutine);
        pendingSaveRoutine = null;
    }

    void FlushPendingSave()
    {
        CancelPendingSaveRoutine();

        // If the latest revision is already on disk/in flight, wait for that exact
        // snapshot instead of enqueuing a second identical write during OnDisable.
        if (saveDirty && hasPendingSaveWrite &&
            latestQueuedSaveRevision == saveRevision &&
            pendingSaveWrite != null && pendingSaveWrite.IsCompleted)
            WaitForPendingSaveWrite();

        if (saveDirty)
            QueueSaveSnapshot();

        WaitForPendingSaveWrite();
    }

    void QueueSaveSnapshot()
    {
        if (NewerSavePresent || !saveDirty) return;

        try
        {
            Current.worldMemory = WorldMemoryLedger.Sanitize(Current.worldMemory);
            if (Current.worldConsequences == null)
                Current.worldConsequences = new WorldConsequenceSaveData();
            if (Current.worldConsequences.regions == null)
                Current.worldConsequences.regions = Array.Empty<WorldConsequenceState>();
            for (int i = 0; i < Current.worldConsequences.regions.Length; i++)
                WorldConsequenceModel.Sanitize(Current.worldConsequences.regions[i]);

            Current.schemaVersion = CurrentSchemaVersion;
            Current.savedAtUtcTicks = DateTime.UtcNow.Ticks;
            // Unity serialization stays on the main thread. Only immutable UTF-8 bytes
            // and raw filesystem operations cross to the worker.
            byte[] payload = System.Text.Encoding.UTF8.GetBytes(JsonUtility.ToJson(Current, false));
            string savePath = SavePath;
            bool recoverFromBackup = usingBackup;
            long snapshotRevision = saveRevision;
            latestQueuedSaveRevision = snapshotRevision;
#if UNITY_WEBGL && !UNITY_EDITOR
            // WebAssembly does not support managed C# worker threads. Keep the same
            // atomic temp/backup file policy, write synchronously on the main thread,
            // then ask the browser IDBFS bridge to persist the virtual filesystem.
            try
            {
                WriteSavePayload(payload, savePath, recoverFromBackup);
                lastSaveFileWriteSucceeded = true;
                hasPendingSaveWrite = false;
                usingBackup = false;
                if (latestQueuedSaveRevision == saveRevision)
                    saveDirty = false;
                DeadEarthWebStorageBridge.SyncPersistentData();
            }
            catch (Exception exception)
            {
                lastSaveFileWriteSucceeded = false;
                Debug.LogError("Browser save failed; the previous save or backup was preserved where possible. " + exception);
            }
#else
            Task previousWrite = pendingSaveWrite;

            hasPendingSaveWrite = true;
            pendingSaveWrite = Task.Run(() =>
            {
                if (previousWrite != null)
                {
                    try { previousWrite.GetAwaiter().GetResult(); }
                    catch { /* Each queued writer records its own failure. */ }
                }

                try
                {
                    WriteSavePayload(payload, savePath, recoverFromBackup);
                    lastSaveFileWriteSucceeded = true;
                }
                catch (Exception exception)
                {
                    lastSaveFileWriteSucceeded = false;
                    lock (saveWriteErrorGate)
                        pendingSaveWriteError = exception.ToString();
                }
            });
#endif
        }
        catch (Exception exception)
        {
            Debug.LogError("Save snapshot could not be serialized; previous save data was retained. " + exception);
        }
    }

    void WaitForPendingSaveWrite()
    {
        if (!hasPendingSaveWrite) return;
        try
        {
            pendingSaveWrite.GetAwaiter().GetResult();
        }
        catch (Exception exception)
        {
            lastSaveFileWriteSucceeded = false;
            lock (saveWriteErrorGate) pendingSaveWriteError = exception.ToString();
        }

        hasPendingSaveWrite = false;
        if (lastSaveFileWriteSucceeded)
        {
            usingBackup = false;
            if (latestQueuedSaveRevision == saveRevision)
                saveDirty = false;
        }
        ReportPendingSaveWriteError();
    }

    void ReportPendingSaveWriteError()
    {
        string error;
        lock (saveWriteErrorGate)
        {
            error = pendingSaveWriteError;
            pendingSaveWriteError = null;
        }
        if (!string.IsNullOrEmpty(error))
            Debug.LogError("Asynchronous save failed; the prior save or backup was preserved where possible. " + error);
    }

    void Update()
    {
        if (!hasPendingSaveWrite || pendingSaveWrite == null || !pendingSaveWrite.IsCompleted)
            return;
        hasPendingSaveWrite = false;
        if (lastSaveFileWriteSucceeded)
        {
            usingBackup = false;
            if (latestQueuedSaveRevision == saveRevision)
                saveDirty = false;
        }
        ReportPendingSaveWriteError();
    }

    static void WriteSavePayload(byte[] payload, string savePath, bool recoverFromBackup)
    {
        string temp = savePath + ".tmp";
        string backup = savePath + BackupSuffix;
        try
        {
            using (var file = new FileStream(temp, FileMode.Create, FileAccess.Write, FileShare.None))
            {
                file.Write(payload, 0, payload.Length);
                file.Flush(true);
            }
            // Do not rotate a known-invalid primary over the only valid backup.
            if (recoverFromBackup && File.Exists(savePath)) File.Delete(savePath);
            if (!File.Exists(savePath))
            {
                File.Move(temp, savePath);
                return;
            }
            try
            {
                if (File.Exists(backup)) File.Delete(backup);
                File.Replace(temp, savePath, backup);
            }
            catch (PlatformNotSupportedException) { ReplaceWithRollback(temp, savePath, backup); }
            catch (NotSupportedException) { ReplaceWithRollback(temp, savePath, backup); }
            catch (IOException) { ReplaceWithRollback(temp, savePath, backup); }
        }
        catch
        {
            try { if (File.Exists(temp)) File.Delete(temp); } catch { }
            throw;
        }
    }

    // Filesystem-only fallback. The path is captured on the Unity main thread;
    // never evaluate Application.persistentDataPath from the background save worker.
    static void ReplaceWithRollback(string temp, string savePath, string backup)
    {
        if (File.Exists(backup)) File.Delete(backup);
        File.Copy(savePath, backup);
        File.Delete(savePath);
        try { File.Move(temp, savePath); }
        catch
        {
            if (!File.Exists(savePath) && File.Exists(backup)) File.Copy(backup, savePath);
            throw;
        }
    }

    public void Load()
    {
        if (pendingSaveRoutine != null || saveDirty)
            FlushPendingSave();
        else
            WaitForPendingSaveWrite();
        NewerSavePresent = false;
        usingBackup = false;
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
            int sourceVersion = version.schemaVersion;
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
            if (loaded.completedCampaignMissionIds == null)
                loaded.completedCampaignMissionIds = Array.Empty<string>();
            if (loaded.inventoryItemIds == null) loaded.inventoryItemIds = Array.Empty<string>();
            if (loaded.inventoryQuantities == null) loaded.inventoryQuantities = Array.Empty<int>();
            if (loaded.collectedWorldLootIds == null)
                loaded.collectedWorldLootIds = Array.Empty<string>();
            if (loaded.completedWorldActionIds == null)
                loaded.completedWorldActionIds = Array.Empty<string>();
            if (loaded.completedWorldActionIds.Length > 256)
                Array.Resize(ref loaded.completedWorldActionIds, 256);

            // Schema v4 introduces an optional world-memory payload. Legacy v1-v3
            // saves keep all existing campaign progress and start with an empty ledger.
            loaded.worldMemory = WorldMemoryLedger.Sanitize(loaded.worldMemory);

            // Schema v5 adds bounded regional consequence state. Older campaign saves
            // receive a clean regional baseline without losing any existing progress.
            if (sourceVersion < 6 || !loaded.hasSurvivalState)
            {
                loaded.hasSurvivalState = true;
                loaded.survivalHydration = 100f;
                loaded.survivalNutrition = 100f;
                loaded.survivalFatigue = 0f;
                loaded.survivalStress = 0f;
            }
            loaded.survivalHydration = Mathf.Clamp(IsFinite(loaded.survivalHydration) ? loaded.survivalHydration : 100f, 0f, 100f);
            loaded.survivalNutrition = Mathf.Clamp(IsFinite(loaded.survivalNutrition) ? loaded.survivalNutrition : 100f, 0f, 100f);
            loaded.survivalFatigue = Mathf.Clamp(IsFinite(loaded.survivalFatigue) ? loaded.survivalFatigue : 0f, 0f, 100f);
            loaded.survivalStress = Mathf.Clamp(IsFinite(loaded.survivalStress) ? loaded.survivalStress : 0f, 0f, 100f);
            if (loaded.worldConsequences == null)
                loaded.worldConsequences = new WorldConsequenceSaveData();
            if (loaded.worldConsequences.schemaVersion != 1)
                loaded.worldConsequences = new WorldConsequenceSaveData();
            if (loaded.worldConsequences.regions == null)
                loaded.worldConsequences.regions = Array.Empty<WorldConsequenceState>();
            for (int i = 0; i < loaded.worldConsequences.regions.Length; i++)
                WorldConsequenceModel.Sanitize(loaded.worldConsequences.regions[i]);

            int inventoryEntries = Mathf.Min(
                loaded.inventoryItemIds.Length, loaded.inventoryQuantities.Length);
            if (loaded.inventoryItemIds.Length != inventoryEntries)
                Array.Resize(ref loaded.inventoryItemIds, inventoryEntries);
            if (loaded.inventoryQuantities.Length != inventoryEntries)
                Array.Resize(ref loaded.inventoryQuantities, inventoryEntries);
            if (sourceVersion < 3)
            {
                // Older builds granted the AR-4 from the first cache. Preserve existing
                // player loadouts rather than retroactively relocking their equipped rifle.
                loaded.unlockedWeaponIds = new[] { "K9", "AR4" };
                if (string.IsNullOrWhiteSpace(loaded.selectedPrimaryWeaponId))
                    loaded.selectedPrimaryWeaponId = "AR4";
            }
            else
            {
                if (loaded.unlockedWeaponIds == null || loaded.unlockedWeaponIds.Length == 0)
                    loaded.unlockedWeaponIds = new[] { "K9" };
                if (string.IsNullOrWhiteSpace(loaded.selectedPrimaryWeaponId))
                    loaded.selectedPrimaryWeaponId = "AR4";
            }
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
            loaded.schemaVersion = CurrentSchemaVersion;
            return true;
        }
        catch (ArgumentException)
        {
            loaded = null;
            return false;
        }
    }

    public static void SaveCurrent()
    {
        if (Instance != null) Instance.Save();
    }

    /// <summary>
    /// Persists an authoritative progression or inventory mutation before control returns.
    /// The immutable payload is still written by the background worker; this waits only at
    /// critical, infrequent commit points such as objectives, choices and item transfers.
    /// </summary>
    public void SaveImmediate()
    {
        if (NewerSavePresent) return;

        // Call sites often mutate Current directly and use this API as their only
        // persistence signal. Mark a new revision here; never rely on a preceding
        // debounced Save() having been scheduled by the same caller.
        saveDirty = true;
        saveRevision++;
        FlushPendingSave();
    }

    public static void SaveCurrentImmediate()
    {
        if (Instance != null) Instance.SaveImmediate();
    }

    public static bool DeleteSave()
    {
        if (Instance == null || Instance.NewerSavePresent) return false;
        Instance.CancelPendingSaveRoutine();
        Instance.saveDirty = false; // New campaign deliberately discards the previous run.
        Instance.WaitForPendingSaveWrite();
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
        DeadEarthWebStorageBridge.SyncPersistentData();
        if (allDeleted)
        {
            Instance.Current = new AdventureSaveData();
            Instance.saveDirty = false;
        }
        else
        {
            Instance.saveDirty = true;
            Debug.LogError("New game requested, but one or more old save files could not be removed.");
        }
        return allDeleted;
    }

    static bool IsFinite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);

    void OnApplicationPause(bool paused)
    {
        applicationPaused = paused;
        if (paused) FlushPendingSave();
    }

    void OnApplicationFocus(bool hasFocus)
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        if (!hasFocus)
        {
            FlushPendingSave();
            DeadEarthWebStorageBridge.SyncPersistentData();
        }
#endif
    }

    void OnApplicationQuit()
    {
        applicationPaused = true;
        FlushPendingSave();
    }

    void OnDisable()
    {
        if (Instance == this)
            FlushPendingSave();
    }

    void OnDestroy()
    {
        if (Instance != this) return;
        FlushPendingSave();
        Instance = null;
    }
}

/// <summary>
/// Flushes Unity's WebGL IDBFS-backed persistentDataPath into browser IndexedDB.
/// No-op on native platforms; called only after save/settings mutations or page suspension.
/// </summary>
public static class DeadEarthWebStorageBridge
{
#if UNITY_WEBGL && !UNITY_EDITOR
    [System.Runtime.InteropServices.DllImport("__Internal")]
    private static extern void DE_SyncPersistentData();
#endif

    private static bool warningLogged;

    public static void SyncPersistentData()
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        try
        {
            DE_SyncPersistentData();
        }
        catch (Exception exception)
        {
            if (warningLogged) return;
            warningLogged = true;
            Debug.LogWarning("Browser persistent storage sync could not be requested: " + exception.Message);
        }
#endif
    }
}
