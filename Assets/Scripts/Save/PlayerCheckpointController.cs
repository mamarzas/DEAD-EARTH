using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using DeadEarth.App;
using DeadEarth.Combat;
using DeadEarth.Story;

/// <summary>Owns player checkpoint restoration and death recovery for the offline slice.</summary>
[DisallowMultipleComponent]
[RequireComponent(typeof(HealthComponent))]
public sealed class PlayerCheckpointController : MonoBehaviour
{
    [SerializeField, Min(0f)] private float respawnDelay = 2f;
    private HealthComponent health;
    private CharacterController characterController;
    private ThirdPersonExplorer movement;
    private WeaponController weapon;
    private InteractionProbe interaction;
    private bool respawning;
    private Vector3 spawn;

    private void Awake()
    {
        spawn = transform.position;
        health = GetComponent<HealthComponent>();
        characterController = GetComponent<CharacterController>();
        movement = GetComponent<ThirdPersonExplorer>();
        weapon = GetComponent<WeaponController>();
        interaction = GetComponent<InteractionProbe>();
    }

    private void OnEnable()
    {
        if (health != null) health.Died += HandleDeath;
    }

    private IEnumerator Start()
    {
        for (int i = 0; i < 120 && AdventureSaveSystem.Instance == null; i++) yield return null;
        AdventureSaveSystem save = AdventureSaveSystem.Instance;
        if (save == null) yield break;
        MigrateLegacyWorldPositions(save);

        string scene = SceneManager.GetActiveScene().name;
        bool hasLocalPlayerPosition = save.Current.hasPlayerPosition &&
            string.Equals(save.Current.lastScene, scene, System.StringComparison.Ordinal);
        bool hasLocalCheckpoint = save.Current.hasCheckpoint &&
            string.Equals(save.Current.checkpointScene, scene, System.StringComparison.Ordinal);
        bool discardedForeignPosition = false;

        // Validate player and checkpoint transforms independently. A valid local player
        // position must not leave a foreign checkpoint behind to hijack the next respawn.
        if (save.Current.hasPlayerPosition && !hasLocalPlayerPosition)
        {
            save.Current.hasPlayerPosition = false;
            save.Current.playerPosition = new float[3];
            discardedForeignPosition = true;
        }
        if (save.Current.hasCheckpoint && !hasLocalCheckpoint)
        {
            save.Current.hasCheckpoint = false;
            save.Current.checkpointId = string.Empty;
            save.Current.checkpointScene = string.Empty;
            save.Current.checkpointPosition = new float[3];
            discardedForeignPosition = true;
        }

        if (hasLocalPlayerPosition)
        {
            RestorePosition(save.GetSavedPosition());
        }
        else if (hasLocalCheckpoint)
        {
            RestorePosition(save.GetCheckpointPosition());
        }
        else
        {
            // No scene-owned transform exists. Establish this scene's authored spawn
            // as its new resume position rather than carrying coordinates from elsewhere.
            save.CapturePlayer(transform, scene);
            discardedForeignPosition = true;
        }

        if (discardedForeignPosition)
            save.SaveImmediate();
    }


    private static void MigrateLegacyWorldPositions(AdventureSaveSystem save)
    {
        if (save == null || save.Current == null || save.Current.campaignWorldScaleRevision >= 1)
            return;

        CampaignMissionWorldProfile profile =
            CampaignMissionWorldProfileLibrary.Find(save.Current.campaignMissionId);
        if (profile != null && profile.applyRuntimeScale)
        {
            if (save.Current.hasPlayerPosition && save.Current.playerPosition != null &&
                save.Current.playerPosition.Length == 3)
            {
                Vector3 legacy = new Vector3(save.Current.playerPosition[0],
                    save.Current.playerPosition[1], save.Current.playerPosition[2]);
                Vector3 mapped = profile.MapPosition(legacy);
                save.Current.playerPosition = new[] { mapped.x, mapped.y, mapped.z };
            }

            if (save.Current.hasCheckpoint && save.Current.checkpointPosition != null &&
                save.Current.checkpointPosition.Length == 3)
            {
                Vector3 legacy = new Vector3(save.Current.checkpointPosition[0],
                    save.Current.checkpointPosition[1], save.Current.checkpointPosition[2]);
                Vector3 mapped = profile.MapPosition(legacy);
                save.Current.checkpointPosition = new[] { mapped.x, mapped.y, mapped.z };
            }
        }

        // The revision is persisted so a second load never scales an already-world-space
        // position again. Schema v5 and earlier default to revision zero.
        save.Current.campaignWorldScaleRevision = 1;
        save.SaveImmediate();
    }

    private void HandleDeath()
    {
        if (respawning || !isActiveAndEnabled) return;

        // Death recovery is deterministic: an app interruption during the respawn delay
        // must resume at the last safe scene-local position with the same live ammunition,
        // not resurrect the stale pre-damage health value from an older snapshot.
        AdventureSaveSystem save = AdventureSaveSystem.Instance;
        if (save != null)
        {
            AdventureSaveData data = save.Current;
            CaptureVitalsAndLoadout(data);
            if (health != null) data.vitality = health.MaximumHealth;

            bool validCheckpoint = data.hasCheckpoint &&
                !string.IsNullOrWhiteSpace(data.checkpointScene) &&
                CampaignMissionSceneCatalog.IsCampaignScene(data.checkpointScene) &&
                Application.CanStreamedLevelBeLoaded(data.checkpointScene) &&
                data.checkpointPosition != null && data.checkpointPosition.Length == 3 &&
                IsFinite(data.checkpointPosition[0]) &&
                IsFinite(data.checkpointPosition[1]) &&
                IsFinite(data.checkpointPosition[2]);

            if (validCheckpoint)
            {
                // Commit the actual respawn destination before the coroutine begins.
                // An app interruption during the death delay must resume at the same
                // checkpoint, not at an older pause snapshot near the death location.
                data.playerPosition = (float[])data.checkpointPosition.Clone();
                data.hasPlayerPosition = true;
                data.lastScene = data.checkpointScene;
            }
            else
            {
                data.hasPlayerPosition = false;
                data.playerPosition = new float[3];
                data.lastScene = SceneManager.GetActiveScene().name;
                data.hasCheckpoint = false;
                data.checkpointId = string.Empty;
                data.checkpointScene = string.Empty;
                data.checkpointPosition = new float[3];
            }

            save.SaveImmediate();
        }

        if (movement != null) movement.enabled = false;
        if (weapon != null) weapon.enabled = false;
        if (interaction != null) interaction.enabled = false;
        StartCoroutine(RespawnRoutine());
    }

    private IEnumerator RespawnRoutine()
    {
        respawning = true;
        yield return new WaitForSecondsRealtime(respawnDelay);

        AdventureSaveSystem save = AdventureSaveSystem.Instance;
        bool useCheckpoint = save != null && save.Current.hasCheckpoint;
        string destinationScene = useCheckpoint
            ? save.Current.checkpointScene
            : save != null ? save.Current.lastScene : SceneManager.GetActiveScene().name;
        Vector3 destination = useCheckpoint
            ? save.GetCheckpointPosition()
            : save != null && save.Current.hasPlayerPosition
                ? save.GetSavedPosition()
                : spawn;

        string activeScene = SceneManager.GetActiveScene().name;
        bool destinationIsCampaignScene =
            CampaignMissionSceneCatalog.IsCampaignScene(destinationScene);
        if (!destinationIsCampaignScene)
        {
            destination = spawn;
            ClearForeignSceneLocalState(save, activeScene);
        }
        else if (!string.Equals(destinationScene, activeScene, System.StringComparison.Ordinal))
        {
            GameFlowController flow = GameFlowController.Instance;
            bool canEnterDestination = save != null &&
                Application.CanStreamedLevelBeLoaded(destinationScene) &&
                flow != null && flow.State != GameFlowState.Loading;
            if (canEnterDestination)
            {
                // A cross-scene respawn destroys this actor. Persist its restored health
                // and exact live magazine/reserve values before the destination scene
                // rebuilds the player from the save payload.
                if (health != null) health.RestoreFull();
                CaptureVitalsAndLoadout(save.Current);
                save.Current.playerPosition = new[] { destination.x, destination.y, destination.z };
                save.Current.hasPlayerPosition = true;
                save.Current.lastScene = destinationScene;
                save.SaveImmediate();

                flow.LoadChapter(destinationScene);
                // The old actor must never commit a fallback position while a large
                // destination scene is still loading; doing so could overwrite the
                // destination resume transform just before the new scene bootstraps.
                while (SceneManager.GetActiveScene().name == activeScene &&
                       GameFlowController.Instance != null &&
                       GameFlowController.Instance.State == GameFlowState.Loading)
                    yield return null;

                if (SceneManager.GetActiveScene().name != activeScene)
                    yield break;
            }

            // Do not retry a checkpoint in a missing scene after every death. If the
            // destination could not be loaded, discard only transforms not owned by the
            // active scene and establish a fresh local spawn below.
            destination = spawn;
            ClearForeignSceneLocalState(save, activeScene);
        }

        RestorePosition(destination);
        RestoreControlAfterRecoveryFailure();
        if (save != null)
        {
            CaptureVitalsAndLoadout(save.Current);
            save.CapturePlayer(transform, SceneManager.GetActiveScene().name);
            save.SaveImmediate();
        }
    }

    private void CaptureVitalsAndLoadout(AdventureSaveData data)
    {
        if (data == null) return;

        if (health != null)
            data.vitality = health.CurrentHealth;

        if (!data.hasLoadout || weapon == null || weapon.CurrentWeapon == null)
            return;

        if (data.rifleEquipped)
        {
            data.rifleClip = weapon.MagazineAmmo;
            data.rifleReserve = weapon.ReserveAmmo;
        }
        else
        {
            data.pistolClip = weapon.MagazineAmmo;
            data.pistolReserve = weapon.ReserveAmmo;
        }
    }

    private static void ClearForeignSceneLocalState(
        AdventureSaveSystem save,
        string activeScene)
    {
        if (save == null || save.Current == null) return;

        if (save.Current.hasPlayerPosition &&
            !string.Equals(save.Current.lastScene, activeScene, System.StringComparison.Ordinal))
        {
            save.Current.hasPlayerPosition = false;
            save.Current.playerPosition = new float[3];
        }

        if (save.Current.hasCheckpoint &&
            !string.Equals(save.Current.checkpointScene, activeScene, System.StringComparison.Ordinal))
        {
            save.Current.hasCheckpoint = false;
            save.Current.checkpointId = string.Empty;
            save.Current.checkpointScene = string.Empty;
            save.Current.checkpointPosition = new float[3];
        }

        // RespawnRoutine persists the corrected local spawn and cleared foreign
        // transforms together after the player controller has been restored.
    }

    private void RestoreControlAfterRecoveryFailure()
    {
        if (health != null) health.RestoreFull();
        if (movement != null)
        {
            movement.ResetMotion();
            movement.enabled = true;
        }
        if (weapon != null) weapon.enabled = true;
        if (interaction != null) interaction.enabled = true;
        respawning = false;
    }

    private void RestorePosition(Vector3 position)
    {
        if (!IsFinite(position.x) || !IsFinite(position.y) || !IsFinite(position.z))
        {
            Debug.LogError("Saved player position is invalid; keeping the scene spawn point.", this);
            return;
        }

        bool wasEnabled = characterController != null && characterController.enabled;
        if (wasEnabled) characterController.enabled = false;
        transform.position = position;
        if (wasEnabled) characterController.enabled = true;
        if (movement != null) movement.ResetMotion();
    }

    private static bool IsFinite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);

    private void OnApplicationPause(bool paused)
    {
        if (paused) CaptureCurrentPosition();
    }

    private void OnApplicationQuit() => CaptureCurrentPosition();

    private void CaptureCurrentPosition()
    {
        if (health != null && !health.IsAlive) return;
        AdventureSaveSystem save = AdventureSaveSystem.Instance;
        if (save == null) return;
        CaptureVitalsAndLoadout(save.Current);
        save.CapturePlayer(transform, SceneManager.GetActiveScene().name);
        save.SaveImmediate();
    }

    private void OnDisable()
    {
        if (health != null) health.Died -= HandleDeath;
    }
}
