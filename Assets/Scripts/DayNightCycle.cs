using UnityEngine;

namespace ApexOpenWorld
{
    public class DayNightCycle : MonoBehaviour
    {
        public Light sunLight;
        public float dayDurationSeconds = 240f;
        [Range(0f, 1f)] public float timeOfDay = 0.34f; // Morning/midday start

        private void Awake()
        {
            if (sunLight == null)
                sunLight = FindFirstObjectByType<Light>();
        }

        private void Update()
        {
            timeOfDay += Time.deltaTime / Mathf.Max(20f, dayDurationSeconds);
            if (timeOfDay >= 1f) timeOfDay -= 1f;

            float angle = timeOfDay * 360f - 90f;
            if (sunLight != null)
            {
                sunLight.transform.rotation = Quaternion.Euler(angle, 35f, 0f);
                float elevation = Mathf.Clamp01(Mathf.Sin(timeOfDay * Mathf.PI));
                sunLight.intensity = Mathf.Lerp(0.18f, 1.35f, elevation);
                sunLight.color = Color.Lerp(new Color(1f, 0.56f, 0.34f), new Color(1f, 0.96f, 0.9f), elevation);

                RenderSettings.fogColor = Color.Lerp(new Color(0.08f, 0.1f, 0.16f), new Color(0.68f, 0.78f, 0.9f), elevation);
            }
        }
    }
}