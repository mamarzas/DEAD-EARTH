using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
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
    public bool ManagedCapture {get;set;}
    public event System.Action Recovered;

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
        if(useCheckpoint)save.RestoreCheckpoint();
        string destinationScene = useCheckpoint ? save.Current.checkpointScene : save?.Current.lastScene;
        Vector3 destination = useCheckpoint ? save.GetCheckpointPosition() :
            save != null && save.Current.hasPlayerPosition ? save.GetSavedPosition() : spawn;

        if (!string.IsNullOrWhiteSpace(destinationScene) &&
            destinationScene != SceneManager.GetActiveScene().name)
        {
            // Make the destination explicit so the new scene instance cannot prefer a stale resume position.
            if (Application.CanStreamedLevelBeLoaded(destinationScene) && DeadEarth.App.GameFlowController.Instance &&
                DeadEarth.App.GameFlowController.Instance.State!=DeadEarth.App.GameFlowState.Loading)
            {
                save.Current.playerPosition = new[] { destination.x, destination.y, destination.z };
                save.Current.hasPlayerPosition = true;
                save.Current.lastScene = destinationScene;
                save.Save();
                DeadEarth.App.GameFlowController.Instance.LoadChapter(destinationScene);
                yield break;
            }
            destination = spawn;
        }

        RestorePosition(destination);
        if (health != null) health.RestoreFull();
        if (movement != null)
        {
            movement.ResetMotion();
            movement.enabled = true;
        }
        if (weapon != null) weapon.enabled = true;
        if (interaction != null) interaction.enabled = true;
        respawning = false;
        Recovered?.Invoke();
        CaptureCurrentPosition();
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
        if (paused && !ManagedCapture) CaptureCurrentPosition();
    }

    private void OnApplicationQuit() { if(!ManagedCapture)CaptureCurrentPosition(); }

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
