using UnityEngine;
using DeadEarth.App;

namespace DeadEarth.UI
{
    /// <summary>Wire this component to menu buttons through the Inspector.</summary>
    public sealed class MenuAction : MonoBehaviour
    {
        public void Continue() => GameFlowController.Instance?.ContinueGame();
        public void NewGame() => GameFlowController.Instance?.StartNewGame();
        public void OpenSettings() => GameFlowController.Instance?.OpenSettings();
        public void Resume() => GameFlowController.Instance?.Resume();
        public void Pause() => GameFlowController.Instance?.OpenPause();
        public void OpenCredits() => GameFlowController.Instance?.GoTo(GameFlowState.Credits);
        public void Quit() { GameFlowController.Instance?.GoTo(GameFlowState.Exit); Application.Quit(); }
    }
}