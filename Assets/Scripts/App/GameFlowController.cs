using UnityEngine;
using UnityEngine.SceneManagement;

namespace DeadEarth.App
{
    /// <summary>Single owner of high-level app navigation. Attach to a bootstrap object.</summary>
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
        }

        public void GoTo(GameFlowState next)
        {
            if (State == next) return;
            State = next;
            Time.timeScale = next == GameFlowState.Pause || next == GameFlowState.Settings ? 0f : 1f;
        }

        public void StartNewGame()
        {
            AdventureSaveSystem.DeleteSave();
            LoadChapter(firstChapterScene);
        }

        public void ContinueGame()
        {
            var save = AdventureSaveSystem.Instance;
            if (save != null) save.Load();
            string scene = save != null ? save.Current.lastScene : firstChapterScene;
            LoadChapter(string.IsNullOrWhiteSpace(scene) ? firstChapterScene : scene);
        }

        public void LoadChapter(string sceneName)
        {
            if (string.IsNullOrWhiteSpace(sceneName)) return;
            GoTo(GameFlowState.Loading);
            Time.timeScale = 1f;
            SceneManager.LoadSceneAsync(sceneName, LoadSceneMode.Single);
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
            GoTo(GameFlowState.MainMenu);
            SceneManager.LoadScene("MainMenu");
        }

        private void OnApplicationPause(bool paused)
        {
            if (paused) AdventureSaveSystem.SaveCurrent();
        }
        private void OnApplicationQuit() => AdventureSaveSystem.SaveCurrent();
    }
}