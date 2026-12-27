using UnityEngine;
using UnityEngine.SceneManagement;
using DeadEarth.Story;
using DeadEarth.Input;

namespace DeadEarth.App
{
    /// <summary>Single owner of high-level app navigation. Attach to one persistent bootstrap object.</summary>
    public sealed class GameFlowController : MonoBehaviour
    {
        public static GameFlowController Instance { get; private set; }
        public GameFlowState State { get; private set; } = GameFlowState.Boot;
        [SerializeField] private string firstChapterScene = "Chapter01";
        private GameFlowState stateBeforeSettings = GameFlowState.MainMenu;

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            DontDestroyOnLoad(gameObject);
            SceneManager.sceneLoaded += HandleSceneLoaded;
        }

        public void GoTo(GameFlowState next)
        {
            if (State == next) return;
            State = next;
            bool frozen = next == GameFlowState.Pause || next == GameFlowState.Settings ||
                next == GameFlowState.Journal || next == GameFlowState.Intro || next == GameFlowState.ChapterSelect;
            Time.timeScale = frozen ? 0f : 1f;
            if (MobileInputService.Instance) MobileInputService.Instance.ResetInputs();
        }

        public void StartNewGame()
        {
            if (State == GameFlowState.Loading || !Application.CanStreamedLevelBeLoaded(firstChapterScene)) return;
            if (!AdventureSaveSystem.DeleteSave())
            {
                Debug.LogError("New game was not started because existing save files could not be safely removed.");
                return;
            }
            if (CampaignDirector.Instance != null) CampaignDirector.Instance.StartCampaign();
            LoadChapter(firstChapterScene);
        }

        public void ContinueGame()
        {
            AdventureSaveSystem save = AdventureSaveSystem.Instance;
            if (!save || State == GameFlowState.Loading) return;
            save.Load();
            if (!save.CanContinue) return;
            string missionScene = CampaignMissionSceneCatalog.SceneNameForId(
                save.Current.campaignMissionId);
            string scene = !string.IsNullOrWhiteSpace(missionScene) &&
                Application.CanStreamedLevelBeLoaded(missionScene)
                    ? missionScene : save.Current.lastScene;
            if (string.IsNullOrWhiteSpace(scene) ||
                !CampaignMissionSceneCatalog.IsCampaignScene(scene) ||
                !Application.CanStreamedLevelBeLoaded(scene))
                scene = firstChapterScene;
            LoadChapter(scene);
        }

        public static string ResolveSceneOrFallback(string requestedScene, string fallbackScene,
            System.Func<string, bool> canLoad)
        {
            if (string.IsNullOrWhiteSpace(requestedScene) || canLoad == null)
                return string.Empty;
            if (canLoad(requestedScene))
                return requestedScene;

            bool isCampaignScene = CampaignMissionSceneCatalog.IsCampaignScene(requestedScene);
            return isCampaignScene && !string.IsNullOrWhiteSpace(fallbackScene) &&
                canLoad(fallbackScene) ? fallbackScene : string.Empty;
        }

        /// <summary>
        /// Resolves a checkpoint destination using stable save metadata first, then the
        /// actually loaded scene, and finally the configured playable campaign fallback.
        /// This prevents a checkpoint from one mission being restored into another scene.
        /// </summary>
        public static string ResolveCheckpointScene(
            string checkpointScene,
            string lastScene,
            string activeScene,
            string fallbackScene,
            System.Func<string, bool> canLoad)
        {
            if (canLoad == null) return string.Empty;

            if (!string.IsNullOrWhiteSpace(checkpointScene) &&
                CampaignMissionSceneCatalog.IsCampaignScene(checkpointScene) &&
                canLoad(checkpointScene))
                return checkpointScene;

            // The currently loaded scene is authoritative for the live player transform.
            // A stale lastScene value must not pair coordinates with another mission.
            if (!string.IsNullOrWhiteSpace(activeScene) &&
                CampaignMissionSceneCatalog.IsCampaignScene(activeScene) &&
                canLoad(activeScene))
                return activeScene;

            if (!string.IsNullOrWhiteSpace(lastScene) &&
                CampaignMissionSceneCatalog.IsCampaignScene(lastScene) &&
                canLoad(lastScene))
                return lastScene;

            if (!string.IsNullOrWhiteSpace(fallbackScene) &&
                CampaignMissionSceneCatalog.IsCampaignScene(fallbackScene) &&
                canLoad(fallbackScene))
                return fallbackScene;

            return string.Empty;
        }

        public void LoadChapter(string sceneName)
        {
            if (State == GameFlowState.Loading || string.IsNullOrWhiteSpace(sceneName)) return;

            string requestedScene = sceneName;
            sceneName = ResolveSceneOrFallback(requestedScene, firstChapterScene,
                scene => Application.CanStreamedLevelBeLoaded(scene));
            if (string.IsNullOrEmpty(sceneName))
            {
                GoTo(GameFlowState.MainMenu);
                Debug.LogError("No playable scene is available for request: " + requestedScene);
                return;
            }
            if (!string.Equals(requestedScene, sceneName, System.StringComparison.Ordinal))
                Debug.LogWarning("Scene '" + requestedScene + "' is not authored yet. Reusing playable fallback scene '" +
                    sceneName + "' so campaign logic can continue.");

            Time.timeScale = 1f;
            GoTo(GameFlowState.Loading);
            try
            {
                AsyncOperation operation = SceneManager.LoadSceneAsync(sceneName, LoadSceneMode.Single);
                if (operation == null)
                {
                    GoTo(GameFlowState.MainMenu);
                    Debug.LogError("Scene load returned no operation. Is the scene in Build Settings? " + sceneName);
                }
            }
            catch (System.Exception exception)
            {
                GoTo(GameFlowState.MainMenu);
                Debug.LogException(exception);
            }
        }

        private void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            Time.timeScale = 1f;
            switch (scene.name)
            {
                case "Boot": GoTo(GameFlowState.Boot); break;
                case "Intro": GoTo(GameFlowState.Intro); break;
                case "MainMenu": GoTo(GameFlowState.MainMenu); break;
                case "Credits": GoTo(GameFlowState.Credits); break;
                default: GoTo(GameFlowState.Gameplay); break;
            }
        }

        public void OpenPause() { if (State == GameFlowState.Gameplay) GoTo(GameFlowState.Pause); }

        public void Resume()
        {
            if (State == GameFlowState.Settings) GoTo(stateBeforeSettings);
            else if (State == GameFlowState.Pause) GoTo(GameFlowState.Gameplay);
        }

        public void OpenSettings()
        {
            stateBeforeSettings = State;
            GoTo(GameFlowState.Settings);
        }

        public void ReturnToMenu()
        {
            Time.timeScale = 1f;
            LoadChapter("MainMenu");
        }

        private void OnApplicationPause(bool paused)
        {
            if (paused) OpenPause();
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                SceneManager.sceneLoaded -= HandleSceneLoaded;
                Time.timeScale = 1f;
                Instance = null;
            }
        }
    }
}