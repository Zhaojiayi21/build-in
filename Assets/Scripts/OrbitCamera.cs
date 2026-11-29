using UnityEngine;

namespace RopeParticleDemo
{
    /// <summary>
    /// Lightweight orbit rig. Right mouse drags, wheel zooms. The interaction is
    /// deliberately kept off the left button so both demos can use it for grabbing.
    /// </summary>
    public class OrbitCamera : MonoBehaviour
    {
        public DemoApp app;
        public Vector3 target = new Vector3(0f, 3.3f, 0f);
        public float yaw;
        public float pitch = 12f;
        public float distance = 15f;
        public float minDistance = 6f;
        public float maxDistance = 28f;
        public float minPitch = 2f;
        public float maxPitch = 55f;
        public float orbitSpeed = 0.22f;
        public float zoomSpeed = 1.15f;

        Camera _camera;
        Vector3 _smoothTarget;
        float _smoothDistance;
        float _smoothYaw;
        float _smoothPitch;
        bool _dragging;

        public Camera Cam => _camera;

        public void Initialize(Camera camera, DemoApp owner)
        {
            _camera = camera;
            app = owner;
            _smoothTarget = target;
            _smoothDistance = distance;
            _smoothYaw = yaw;
            _smoothPitch = pitch;
            Apply(1f, true);
        }

        public void SetView(Vector3 newTarget, float newYaw, float newPitch,
            float newDistance, float fov = 40f)
        {
            target = newTarget;
            yaw = newYaw;
            pitch = newPitch;
            distance = newDistance;
            _smoothTarget = target;
            _smoothYaw = yaw;
            _smoothPitch = pitch;
            _smoothDistance = distance;
            if (_camera != null) _camera.fieldOfView = fov;
            Apply(1f, true);
        }

        void LateUpdate()
        {
            if (_camera == null) return;

            bool blocked = app != null && app.IsPointerOverUI();
            if (!blocked)
            {
                if (Input.GetMouseButtonDown(1))
                {
                    _dragging = true;
                }

                if (Input.GetMouseButton(1) && _dragging)
                {
                    yaw += Input.GetAxis("Mouse X") * orbitSpeed * 16f;
                    pitch -= Input.GetAxis("Mouse Y") * orbitSpeed * 12f;
                    pitch = Mathf.Clamp(pitch, minPitch, maxPitch);
                }

                float scroll = Input.GetAxis("Mouse ScrollWheel");
                if (Mathf.Abs(scroll) > 0.001f)
                {
                    distance *= Mathf.Clamp(1f - scroll * zoomSpeed, 0.75f, 1.25f);
                }
            }

            if (Input.GetMouseButtonUp(1)) _dragging = false;

            distance = Mathf.Clamp(distance, minDistance, maxDistance);
            float k = 1f - Mathf.Exp(-10f * Time.unscaledDeltaTime);
            _smoothTarget = Vector3.Lerp(_smoothTarget, target, k);
            _smoothYaw = Mathf.Lerp(_smoothYaw, yaw, k);
            _smoothPitch = Mathf.Lerp(_smoothPitch, pitch, k);
            _smoothDistance = Mathf.Lerp(_smoothDistance, distance, k);
            Apply(k, false);
        }

        void Apply(float k, bool instant)
        {
            if (_camera == null) return;
            Quaternion rot = Quaternion.Euler(_smoothPitch, _smoothYaw, 0f);
            Vector3 offset = rot * new Vector3(0f, 0f, -_smoothDistance);
            transform.position = _smoothTarget + offset;
            transform.rotation = Quaternion.LookRotation(_smoothTarget - transform.position,
                Vector3.up);
        }
    }
}
