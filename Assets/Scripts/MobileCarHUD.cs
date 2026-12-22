using UnityEngine;
using UnityEngine.InputSystem;

namespace ApexOpenWorld
{
    public class MobileCarHUD : MonoBehaviour
    {
        public CarController car;
        public FollowCamera followCam;

        private GUIStyle btnStyle;
        private GUIStyle speedStyle;
        private GUIStyle labelStyle;
        private bool stylesReady;

        private void Awake()
        {
            if (car == null) car = FindFirstObjectByType<CarController>();
            if (followCam == null) followCam = FindFirstObjectByType<FollowCamera>();
        }

        private void EnsureStyles()
        {
            if (stylesReady) return;
            stylesReady = true;

            float scale = Mathf.Clamp(Screen.height / 720f, 0.8f, 2.2f);

            btnStyle = new GUIStyle(GUI.skin.button)
            {
                fontSize = Mathf.RoundToInt(22 * scale),
                fontStyle = FontStyle.Bold
            };

            speedStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = Mathf.RoundToInt(44 * scale),
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleRight
            };
            speedStyle.normal.textColor = Color.white;

            labelStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = Mathf.RoundToInt(18 * scale),
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleRight
            };
            labelStyle.normal.textColor = new Color(1f, 0.82f, 0.2f);
        }

        private void Update()
        {
            if (car == null) return;

            var ts = Touchscreen.current;
            if (ts == null) return;

            float w = Screen.width;
            float h = Screen.height;

            bool left = false, right = false, gas = false, brake = false, handbrake = false;

            foreach (var touch in ts.touches)
            {
                if (!touch.press.isPressed) continue;
                Vector2 p = touch.position.ReadValue();
                float ny = h - p.y; // top-down

                if (ny > h * 0.62f)
                {
                    if (p.x < w * 0.16f) left = true;
                    else if (p.x < w * 0.32f) right = true;
                    else if (p.x > w * 0.84f) gas = true;
                    else if (p.x > w * 0.68f) brake = true;
                    else if (p.x > w * 0.56f && p.x <= w * 0.68f) handbrake = true;
                }
            }

            if (left || right || gas || brake || handbrake)
            {
                car.SteerInput = (right ? 1f : 0f) - (left ? 1f : 0f);
                car.ThrottleInput = gas ? 1f : 0f;
                car.BrakeInput = brake ? 1f : 0f;
                car.HandbrakeInput = handbrake;
            }
        }

        private void OnGUI()
        {
            if (car == null) return;
            EnsureStyles();

            float w = Screen.width;
            float h = Screen.height;

            // Top-right telemetry
            GUI.Label(new Rect(w - 260f, 18f, 235f, 56f), $"{Mathf.RoundToInt(car.SpeedKmh)} KM/H", speedStyle);
            GUI.Label(new Rect(w - 260f, 70f, 235f, 30f), $"GEAR {car.CurrentGear}  |  {Mathf.RoundToInt(car.EngineRPM)} RPM", labelStyle);

            // Top-left utility buttons
            if (GUI.Button(new Rect(20f, 20f, 95f, 52f), "CAM", btnStyle) && followCam != null)
                followCam.CycleCameraMode();

            if (GUI.Button(new Rect(125f, 20f, 105f, 52f), "LIGHT", btnStyle))
                car.ToggleHeadlights();

            if (GUI.Button(new Rect(240f, 20f, 100f, 52f), "RESET", btnStyle))
                car.ResetCar();

            // Bottom touch visual guides
            float bh = h * 0.24f;
            float by = h - bh - 18f;

            GUI.Box(new Rect(18f, by, w * 0.14f, bh), "<", btnStyle);
            GUI.Box(new Rect(24f + w * 0.14f, by, w * 0.14f, bh), ">", btnStyle);

            GUI.Box(new Rect(w * 0.56f, by + bh * 0.25f, w * 0.11f, bh * 0.75f), "DRIFT", btnStyle);
            GUI.Box(new Rect(w * 0.68f, by, w * 0.14f, bh), "BRAKE", btnStyle);
            GUI.Box(new Rect(w * 0.84f, by, w * 0.14f, bh), "GAS", btnStyle);
        }
    }
}