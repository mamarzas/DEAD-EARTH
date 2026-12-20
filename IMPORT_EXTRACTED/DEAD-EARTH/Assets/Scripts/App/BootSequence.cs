using System.Collections;
using UnityEngine;
using DeadEarth.Settings;

namespace DeadEarth.App
{
    /// <summary>Boot order: initialize local settings, show optional intro once, then menu.</summary>
    public sealed class BootSequence : MonoBehaviour
    {
        [SerializeField] private CanvasGroup splash;
        [SerializeField, Min(0f)] private float splashSeconds = 1.2f;
        [SerializeField] private bool showIntroOnFirstLaunch = true;
        private const string IntroSeenKey = "intro_seen_v1";

        private IEnumerator Start()
        {
            Application.targetFrameRate = 60;
            QualitySettings.vSyncCount = 0;
            GameSettings.Load();
            if (splash) splash.alpha = 1f;
            yield return new WaitForSecondsRealtime(splashSeconds);
            if (splash) splash.alpha = 0f;
            var flow = GameFlowController.Instance;
            if (showIntroOnFirstLaunch && PlayerPrefs.GetInt(IntroSeenKey, 0) == 0)
                flow.GoTo(GameFlowState.Intro);
            else
                flow.GoTo(GameFlowState.MainMenu);
        }

        public void MarkIntroSeen()
        {
            PlayerPrefs.SetInt(IntroSeenKey, 1);
            PlayerPrefs.Save();
            GameFlowController.Instance.GoTo(GameFlowState.MainMenu);
        }
    }
}