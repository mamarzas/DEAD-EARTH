using UnityEngine;

/// <summary>Forces the native game into portrait orientation on supported mobile platforms.</summary>
public sealed class MobileOrientationLock : MonoBehaviour
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Install()
    {
        if (!Application.isMobilePlatform) return;
        if (FindObjectOfType<MobileOrientationLock>() != null) return;
        var root = new GameObject("MobileOrientationLock");
        DontDestroyOnLoad(root);
        root.AddComponent<MobileOrientationLock>();
    }

    private void Awake() => ApplyPortraitLock();

    private void Update()
    {
        if (!Application.isMobilePlatform) return;
        if (Screen.orientation != ScreenOrientation.Portrait)
            ApplyPortraitLock();
    }

    private static void ApplyPortraitLock()
    {
        Screen.autorotateToPortrait = true;
        Screen.autorotateToPortraitUpsideDown = false;
        Screen.autorotateToLandscapeLeft = false;
        Screen.autorotateToLandscapeRight = false;
        Screen.orientation = ScreenOrientation.Portrait;
    }
}
