using System;
using UnityEngine;

namespace DeadEarth.Core
{
    public enum GamePhase { Boot, MainMenu, Loading, Playing, Paused }

    public sealed class GameState : MonoBehaviour
    {
        public static GameState Instance { get; private set; }
        public GamePhase Phase { get; private set; } = GamePhase.Boot;
        public event Action<GamePhase> PhaseChanged;

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }

        public void SetPhase(GamePhase next)
        {
            if (Phase == next) return;
            Phase = next;
            PhaseChanged?.Invoke(next);
            Time.timeScale = next == GamePhase.Paused ? 0f : 1f;
        }

        private void OnDestroy()
        {
            if (Instance == this) { Time.timeScale = 1f; Instance = null; }
        }
    }
}