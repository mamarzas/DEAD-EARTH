using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using DeadEarth.App;
using DeadEarth.Combat;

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

        string scene = SceneManager.GetActiveScene().name;
        if (save.Current.hasPlayerPosition && save.Current.lastScene == scene)
            RestorePosition(save.GetSavedPosition());
        else if (save.Current.hasCheckpoint && save.Current.checkpointScene == scene)
            RestorePosition(save.GetCheckpointPosition());
        else if (!save.Current.hasPlayerPosition)
        {
            save.CapturePlayer(transform, scene);
            save.Save();
        }
    }

    private void HandleDeath()
    {
        if (respawning || !isActiveAndEnabled) return;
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
        if (!string.IsNullOrWhiteSpace(destinationScene) && destinationScene != activeScene)
        {
            GameFlowController flow = GameFlowController.Instance;
            if (save != null && Application.CanStreamedLevelBeLoaded(destinationScene) &&
                flow != null && flow.State != GameFlowState.Loading)
            {
                // Make the destination explicit before loading so the new scene cannot
                // prefer an obsolete resume position from a different scene.
                save.Current.playerPosition = new[] { destination.x, destination.y, destination.z };
                save.Current.hasPlayerPosition = true;
                save.Current.lastScene = destinationScene;
                save.Save();

                flow.LoadChapter(destinationScene);
                float elapsed = 0f;
                while (elapsed < 8f && SceneManager.GetActiveScene().name == activeScene &&
                       GameFlowController.Instance != null &&
                       GameFlowController.Instance.State == GameFlowState.Loading)
                {
                    yield return null;
                    elapsed += Time.unscaledDeltaTime;
                }

                // A successful scene transition destroys this player. If loading failed,
                // recover locally rather than leaving the player permanently disabled.
                if (SceneManager.GetActiveScene().name != activeScene) yield break;
            }

            destination = spawn;
        }

        RestorePosition(destination);
        RestoreControlAfterRecoveryFailure();
        if (save != null)
        {
            save.CapturePlayer(transform, SceneManager.GetActiveScene().name);
            save.Save();
        }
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
        save.CapturePlayer(transform, SceneManager.GetActiveScene().name);
        save.Save();
    }

    private void OnDisable()
    {
        if (health != null) health.Died -= HandleDeath;
    }
}
