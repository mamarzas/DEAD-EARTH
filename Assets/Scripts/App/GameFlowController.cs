using UnityEngine;
using UnityEngine.SceneManagement;
using DeadEarth.Story;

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
            Time.timeScale = next == GameFlowState.Pause || next == GameFlowState.Settings ? 0f : 1f;
        }

        public void StartNewGame()
        {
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
            if (save != null) save.Load();
            string scene = save != null ? save.Current.lastScene : firstChapterScene;
            LoadChapter(string.IsNullOrWhiteSpace(scene) ? firstChapterScene : scene);
        }

        public void LoadChapter(string sceneName)
        {
            if (string.IsNullOrWhiteSpace(sceneName)) return;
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
            if (paused) AdventureSaveSystem.SaveCurrent();
        }

        private void OnApplicationQuit() => AdventureSaveSystem.SaveCurrent();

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