using UnityEngine;

namespace DeadEarth.World
{
    public sealed class DayNightCycle : MonoBehaviour
    {
        [SerializeField] private Light sun;
        [SerializeField, Min(1f)] private float fullDaySeconds = 1200f;
        [SerializeField, Range(0f, 1f)] private float timeOfDay = 0.35f;
        [SerializeField] private Gradient ambientColor;
        [SerializeField] private AnimationCurve sunIntensity = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);

        public float TimeOfDay => timeOfDay;

        private void Update()
        {
            timeOfDay = Mathf.Repeat(timeOfDay + Time.deltaTime / fullDaySeconds, 1f);
            float sunAngle = timeOfDay * 360f - 90f;
            if (sun != null)
            {
                sun.transform.rotation = Quaternion.Euler(sunAngle, 170f, 0f);
                float daylight = Mathf.Clamp01(Mathf.Sin(timeOfDay * Mathf.PI * 2f - Mathf.PI * 0.5f) * 0.5f + 0.5f);
                sun.intensity = sunIntensity.Evaluate(daylight);
            }
            RenderSettings.ambientLight = ambientColor.Evaluate(timeOfDay);
        }

        public void SetTime(float normalizedTime) { timeOfDay = Mathf.Repeat(normalizedTime, 1f); }
    }
}