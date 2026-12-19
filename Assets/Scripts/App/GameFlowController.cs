using System;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace DeadEarth.App
{
    /// <summary>Single owner of high-level app navigation. Attach to a bootstrap object.</summary>
    public sealed class GameFlowController : MonoBehaviour
    {
        public static GameFlowController Instance { get; private set; }
        public GameFlowState State { get; private set; } = GameFlowState.Boot;
        public event Action<GameFlowState> StateChanged;
        [SerializeField] private string firstChapterScene = "Chapter01";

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
            StateChanged?.Invoke(State);
            Time.timeScale = next == GameFlowState.Pause || next == GameFlowState.Settings ? 0f : 1f;
        }

        public void StartNewGame()
        {
            AdventureSaveSystem.DeleteSave();
            LoadChapter(firstChapterScene);
        }

        public void ContinueGame()
        {
            var save = AdventureSaveSystem.Load();
            LoadChapter(string.IsNullOrWhiteSpace(save.sceneName) ? firstChapterScene : save.sceneName);
        }

        public void LoadChapter(string sceneName)
        {
            if (string.IsNullOrWhiteSpace(sceneName)) return;
            GoTo(GameFlowState.Loading);
            Time.timeScale = 1f;
            SceneManager.LoadSceneAsync(sceneName, LoadSceneMode.Single);
        }

        public void OpenPause() { if (State == GameFlowState.Gameplay) GoTo(GameFlowState.Pause); }
        public void Resume() { if (State == GameFlowState.Pause || State == GameFlowState.Settings) GoTo(GameFlowState.Gameplay); }
        public void OpenSettings() { GoTo(GameFlowState.Settings); }
        public void ReturnToMenu() { Time.timeScale = 1f; GoTo(GameFlowState.MainMenu); SceneManager.LoadScene("MainMenu"); }

        private void OnApplicationPause(bool paused)
        {
            if (paused) AdventureSaveSystem.SaveCurrent();
        }
        private void OnApplicationQuit() => AdventureSaveSystem.SaveCurrent();
    }
}