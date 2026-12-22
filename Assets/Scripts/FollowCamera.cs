using UnityEngine;

namespace ApexOpenWorld
{
    public class FollowCamera : MonoBehaviour
    {
        public Transform target;
        public CarController car;

        public Vector3 chaseOffset = new Vector3(0f, 3.1f, -7.2f);
        public Vector3 hoodOffset = new Vector3(0f, 1.32f, 0.55f);
        public float followStiffness = 7.5f;
        public float rotationStiffness = 6.5f;
        public float baseFOV = 62f;
        public float maxSpeedFOV = 82f;

        public int CameraMode { get; private set; } // 0 = chase, 1 = close chase, 2 = hood

        private Camera cam;

        private void Awake()
        {
            cam = GetComponent<Camera>();
            if (cam == null) cam = Camera.main;
        }

        private void Start()
        {
            if (target == null)
            {
                car = FindFirstObjectByType<CarController>();
                if (car != null) target = car.transform;
            }
        }

        public void CycleCameraMode()
        {
            CameraMode = (CameraMode + 1) % 3;
        }

        private void LateUpdate()
        {
            if (target == null) return;

            Vector3 desiredOffset = CameraMode switch
            {
                1 => new Vector3(0f, 2.35f, -5.2f),
                2 => hoodOffset,
                _ => chaseOffset
            };

            Vector3 desiredPos = target.TransformPoint(desiredOffset);
            if (desiredPos.y < target.position.y + 0.8f)
                desiredPos.y = target.position.y + 0.8f;

            if (CameraMode == 2)
            {
                transform.position = desiredPos;
                transform.rotation = target.rotation;
            }
            else
            {
                transform.position = Vector3.Lerp(transform.position, desiredPos, Time.deltaTime * followStiffness);
                Vector3 lookTarget = target.position + target.forward * 6f + Vector3.up * 1.15f;
                Quaternion desiredRot = Quaternion.LookRotation(lookTarget - transform.position);
                transform.rotation = Quaternion.Slerp(transform.rotation, desiredRot, Time.deltaTime * rotationStiffness);
            }

            if (cam != null && car != null)
            {
                float t = Mathf.Clamp01(car.SpeedKmh / 220f);
                cam.fieldOfView = Mathf.Lerp(cam.fieldOfView, Mathf.Lerp(baseFOV, maxSpeedFOV, t), Time.deltaTime * 4f);
            }
        }
    }
}