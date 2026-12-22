using UnityEngine;
using UnityEngine.InputSystem;

namespace ApexOpenWorld
{
    [RequireComponent(typeof(Rigidbody))]
    public class CarController : MonoBehaviour
    {
        [Header("Engine & Drivetrain")]
        public float maxMotorTorque = 2400f;
        public float maxBrakeTorque = 4200f;
        public float handbrakeTorque = 6500f;
        public float maxSteerAngle = 32f;
        public float highSpeedSteerAngle = 12f;
        public float topSpeedKmh = 240f;
        public bool allWheelDrive = true;

        [Header("Wheel Settings")]
        public float wheelRadius = 0.36f;
        public float suspensionDistance = 0.22f;
        public float springStrength = 38000f;
        public float damperStrength = 4800f;

        [Header("Runtime Telemetry")]
        public float SpeedKmh { get; private set; }
        public int CurrentGear { get; private set; } = 1;
        public float EngineRPM { get; private set; } = 800f;
        public bool IsBraking { get; private set; }
        public bool IsHandbraking { get; private set; }

        // Mobile UI input hooks
        public float ThrottleInput { get; set; }
        public float BrakeInput { get; set; }
        public float SteerInput { get; set; }
        public bool HandbrakeInput { get; set; }

        private Rigidbody rb;
        private WheelCollider[] wheelColliders = new WheelCollider[4];
        private Transform[] wheelMeshes = new Transform[4];
        private Renderer[] brakeLightRenderers;
        private Light[] headlights;
        private bool headlightsOn = true;

        private readonly float[] gearRatios = { 3.5f, 2.2f, 1.55f, 1.18f, 0.92f, 0.74f };
        private readonly float[] gearSpeedLimits = { 42f, 78f, 118f, 162f, 205f, 260f };

        private void Awake()
        {
            rb = GetComponent<Rigidbody>();
            rb.mass = 1480f;
            rb.linearDamping = 0.04f;
            rb.angularDamping = 0.25f;
            rb.centerOfMass = new Vector3(0f, -0.35f, 0.1f);
            rb.interpolation = RigidbodyInterpolation.Interpolate;

            BuildVehicleIfMissing();
        }

        private void BuildVehicleIfMissing()
        {
            if (transform.Find("Chassis") != null) return;

            Shader litShader = Resources.Load<Shader>("NeonLit") ?? Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");

            Material bodyMat = CreateMat(litShader, new Color(0.82f, 0.11f, 0.14f), 0.75f, 0.85f);
            Material glassMat = CreateMat(litShader, new Color(0.08f, 0.11f, 0.15f), 0.2f, 0.92f);
            Material tireMat = CreateMat(litShader, new Color(0.11f, 0.11f, 0.12f), 0.05f, 0.22f);
            Material rimMat = CreateMat(litShader, new Color(0.78f, 0.8f, 0.84f), 0.9f, 0.82f);
            Material brakeMat = CreateMat(litShader, new Color(0.95f, 0.08f, 0.05f), 0.1f, 0.7f);
            Material headMat = CreateMat(litShader, new Color(1f, 0.97f, 0.86f), 0.1f, 0.9f);

            // Lower body chassis
            GameObject chassis = CreateBox("Chassis", transform, new Vector3(0f, 0.38f, 0f), new Vector3(1.94f, 0.56f, 4.45f), bodyMat, true);
            // Upper cabin
            CreateBox("Cabin", transform, new Vector3(0f, 0.88f, -0.25f), new Vector3(1.68f, 0.52f, 2.25f), glassMat, false);
            // Roof
            CreateBox("Roof", transform, new Vector3(0f, 1.15f, -0.3f), new Vector3(1.58f, 0.08f, 1.85f), bodyMat, false);
            // Hood scoop / spoiler
            CreateBox("Spoiler", transform, new Vector3(0f, 0.78f, -2.05f), new Vector3(1.75f, 0.08f, 0.35f), tireMat, false);

            // Taillights
            GameObject tlL = CreateBox("Taillight_L", transform, new Vector3(-0.72f, 0.48f, -2.23f), new Vector3(0.42f, 0.14f, 0.06f), brakeMat, false);
            GameObject tlR = CreateBox("Taillight_R", transform, new Vector3(0.72f, 0.48f, -2.23f), new Vector3(0.42f, 0.14f, 0.06f), brakeMat, false);
            brakeLightRenderers = new[] { tlL.GetComponent<Renderer>(), tlR.GetComponent<Renderer>() };

            // Headlights
            CreateBox("Headlight_L", transform, new Vector3(-0.7f, 0.42f, 2.23f), new Vector3(0.38f, 0.13f, 0.06f), headMat, false);
            CreateBox("Headlight_R", transform, new Vector3(0.7f, 0.42f, 2.23f), new Vector3(0.38f, 0.13f, 0.06f), headMat, false);

            headlights = new Light[2];
            headlights[0] = CreateSpotLight("HeadBeam_L", new Vector3(-0.7f, 0.45f, 2.3f));
            headlights[1] = CreateSpotLight("HeadBeam_R", new Vector3(0.7f, 0.45f, 2.3f));

            // 4 Wheels: FL, FR, RL, RR
            Vector3[] wheelPositions =
            {
                new Vector3(-0.92f, 0.08f, 1.38f),
                new Vector3( 0.92f, 0.08f, 1.38f),
                new Vector3(-0.92f, 0.08f, -1.35f),
                new Vector3( 0.92f, 0.08f, -1.35f)
            };

            string[] names = { "FL", "FR", "RL", "RR" };
            for (int i = 0; i < 4; i++)
            {
                GameObject colObj = new GameObject($"WheelCol_{names[i]}");
                colObj.transform.SetParent(transform, false);
                colObj.transform.localPosition = wheelPositions[i];

                WheelCollider wc = colObj.AddComponent<WheelCollider>();
                wc.radius = wheelRadius;
                wc.suspensionDistance = suspensionDistance;
                JointSpring spring = wc.suspensionSpring;
                spring.spring = springStrength;
                spring.damper = damperStrength;
                spring.targetPosition = 0.5f;
                wc.suspensionSpring = spring;

                WheelFrictionCurve fwd = wc.forwardFriction;
                fwd.stiffness = 1.65f;
                wc.forwardFriction = fwd;

                WheelFrictionCurve side = wc.sidewaysFriction;
                side.stiffness = i < 2 ? 1.7f : 1.45f;
                wc.sidewaysFriction = side;

                wheelColliders[i] = wc;

                // Visual wheel
                GameObject meshRoot = new GameObject($"WheelMesh_{names[i]}");
                meshRoot.transform.SetParent(transform, false);
                GameObject tire = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                tire.transform.SetParent(meshRoot.transform, false);
                tire.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
                tire.transform.localScale = new Vector3(wheelRadius * 2f, 0.14f, wheelRadius * 2f);
                Destroy(tire.GetComponent<Collider>());
                tire.GetComponent<Renderer>().sharedMaterial = tireMat;

                GameObject rim = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                rim.transform.SetParent(meshRoot.transform, false);
                rim.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
                rim.transform.localScale = new Vector3(wheelRadius * 1.25f, 0.155f, wheelRadius * 1.25f);
                Destroy(rim.GetComponent<Collider>());
                rim.GetComponent<Renderer>().sharedMaterial = rimMat;

                wheelMeshes[i] = meshRoot.transform;
            }
        }

        private void Update()
        {
            ReadKeyboardFallback();
            UpdateTelemetry();
            UpdateVisuals();
        }

        private void FixedUpdate()
        {
            float speedFactor = Mathf.Clamp01(SpeedKmh / topSpeedKmh);
            float steerAngle = Mathf.Lerp(maxSteerAngle, highSpeedSteerAngle, speedFactor) * SteerInput;

            float motor = 0f;
            float brake = 0f;

            float fwdSpeed = Vector3.Dot(rb.linearVelocity, transform.forward);

            if (ThrottleInput > 0.01f)
            {
                if (SpeedKmh < topSpeedKmh)
                    motor = ThrottleInput * maxMotorTorque * (allWheelDrive ? 0.55f : 1f);
            }

            if (BrakeInput > 0.01f)
            {
                if (fwdSpeed > 1.5f)
                {
                    brake = BrakeInput * maxBrakeTorque;
                }
                else
                {
                    // Reverse
                    motor = -BrakeInput * maxMotorTorque * 0.45f;
                }
            }

            IsBraking = brake > 50f || HandbrakeInput;
            IsHandbraking = HandbrakeInput;

            for (int i = 0; i < 4; i++)
            {
                WheelCollider wc = wheelColliders[i];
                if (wc == null) continue;

                if (i < 2)
                    wc.steerAngle = steerAngle;

                if (allWheelDrive || i >= 2)
                    wc.motorTorque = motor;
                else
                    wc.motorTorque = 0f;

                if (HandbrakeInput && i >= 2)
                    wc.brakeTorque = handbrakeTorque;
                else
                    wc.brakeTorque = brake;
            }

            // Downforce for high-speed stability
            rb.AddForce(-transform.up * rb.linearVelocity.sqrMagnitude * 0.45f);
        }

        private void ReadKeyboardFallback()
        {
            var kb = Keyboard.current;
            if (kb == null) return;

            if (kb.wKey.isPressed || kb.upArrowKey.isPressed) ThrottleInput = 1f;
            else if (kb.wKey.wasReleasedThisFrame || kb.upArrowKey.wasReleasedThisFrame) ThrottleInput = 0f;

            if (kb.sKey.isPressed || kb.downArrowKey.isPressed) BrakeInput = 1f;
            else if (kb.sKey.wasReleasedThisFrame || kb.downArrowKey.wasReleasedThisFrame) BrakeInput = 0f;

            if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) SteerInput = -1f;
            else if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) SteerInput = 1f;
            else if (kb.aKey.wasReleasedThisFrame || kb.dKey.wasReleasedThisFrame || kb.leftArrowKey.wasReleasedThisFrame || kb.rightArrowKey.wasReleasedThisFrame) SteerInput = 0f;

            HandbrakeInput = kb.spaceKey.isPressed;

            if (kb.lKey.wasPressedThisFrame) ToggleHeadlights();
            if (kb.rKey.wasPressedThisFrame) ResetCar();
        }

        public void ToggleHeadlights()
        {
            headlightsOn = !headlightsOn;
            if (headlights == null) return;
            foreach (var l in headlights)
            {
                if (l != null) l.enabled = headlightsOn;
            }
        }

        public void ResetCar()
        {
            rb.linearVelocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
            transform.position += Vector3.up * 1.5f;
            transform.rotation = Quaternion.Euler(0f, transform.eulerAngles.y, 0f);
        }

        private void UpdateTelemetry()
        {
            SpeedKmh = rb.linearVelocity.magnitude * 3.6f;

            int gear = 1;
            for (int i = 0; i < gearSpeedLimits.Length; i++)
            {
                if (SpeedKmh > gearSpeedLimits[i] && gear < gearSpeedLimits.Length)
                    gear = i + 2;
            }
            CurrentGear = gear;

            float gearRatio = gearRatios[Mathf.Clamp(CurrentGear - 1, 0, gearRatios.Length - 1)];
            EngineRPM = Mathf.Clamp(900f + SpeedKmh * 32f * gearRatio, 900f, 7800f);
        }

        private void UpdateVisuals()
        {
            for (int i = 0; i < 4; i++)
            {
                if (wheelColliders[i] == null || wheelMeshes[i] == null) continue;
                wheelColliders[i].GetWorldPose(out Vector3 pos, out Quaternion rot);
                wheelMeshes[i].SetPositionAndRotation(pos, rot);
            }

            if (brakeLightRenderers != null)
            {
                Color c = IsBraking ? new Color(1f, 0.05f, 0.02f) : new Color(0.45f, 0.04f, 0.02f);
                foreach (var r in brakeLightRenderers)
                {
                    if (r != null && r.material != null) r.material.color = c;
                }
            }
        }

        private Light CreateSpotLight(string name, Vector3 localPos)
        {
            GameObject obj = new GameObject(name);
            obj.transform.SetParent(transform, false);
            obj.transform.localPosition = localPos;
            Light l = obj.AddComponent<Light>();
            l.type = LightType.Spot;
            l.range = 48f;
            l.spotAngle = 58f;
            l.intensity = 6.5f;
            l.color = new Color(1f, 0.96f, 0.88f);
            return l;
        }

        private static GameObject CreateBox(string name, Transform parent, Vector3 localPos, Vector3 scale, Material mat, bool withCollider)
        {
            GameObject obj = GameObject.CreatePrimitive(PrimitiveType.Cube);
            obj.name = name;
            obj.transform.SetParent(parent, false);
            obj.transform.localPosition = localPos;
            obj.transform.localScale = scale;
            obj.GetComponent<Renderer>().sharedMaterial = mat;
            if (!withCollider) Destroy(obj.GetComponent<Collider>());
            return obj;
        }

        private static Material CreateMat(Shader shader, Color color, float metallic, float smoothness)
        {
            Material m = new Material(shader) { color = color };
            if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", metallic);
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smoothness);
            return m;
        }
    }
}