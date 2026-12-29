using UnityEngine;

namespace ChessMaster.View
{
    /// <summary>Kamera orbit yang selalu memperlihatkan seluruh papan di semua rasio layar.</summary>
    public sealed class CameraController : MonoBehaviour
    {
        private Camera cam;
        private float yaw, pitch = 52f, zoom = 1f, targetYaw, targetPitch = 52f;

        public bool Spin;

        public Camera Camera { get { return cam; } }

        public void Init(Camera camera)
        {
            cam = camera;
            cam.fieldOfView = 40f;
            cam.nearClipPlane = 0.1f;
            cam.farClipPlane = 200f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.045f, 0.055f, 0.08f);
        }

        public void FaceWhite() { SetView(0f, 52f); }
        public void FaceBlack() { SetView(180f, 52f); }
        public void TopView() { targetPitch = 89f; }
        public void ResetZoom() { zoom = 1f; }

        private void SetView(float newYaw, float newPitch)
        {
            targetYaw = newYaw;
            targetPitch = newPitch;
        }

        public void Orbit(Vector2 delta)
        {
            targetYaw += delta.x * 0.35f;
            targetPitch = Mathf.Clamp(targetPitch + delta.y * 0.25f, 28f, 89f);
        }

        public void Zoom(float scroll)
        {
            zoom = Mathf.Clamp(zoom * (1f + scroll * 0.03f), 0.65f, 1.5f);
        }

        private void LateUpdate()
        {
            if (cam == null) return;
            if (Spin) targetYaw += 7f * Time.deltaTime;

            float t = 1f - Mathf.Exp(-6f * Time.deltaTime);
            yaw = Mathf.LerpAngle(yaw, targetYaw, t);
            pitch = Mathf.Lerp(pitch, targetPitch, t);

            Quaternion rotation = Quaternion.Euler(pitch, yaw, 0f);
            Vector3 focus = new Vector3(0f, 0.2f, 0f);

            // Cari jarak terdekat yang masih memuat semua sudut papan di antara bilah UI.
            float near = 6f, far = 60f;
            for (int i = 0; i < 14; i++)
            {
                float mid = (near + far) * 0.5f;
                Place(focus, rotation, mid);
                if (BoardFits()) far = mid; else near = mid;
            }
            Place(focus, rotation, far * zoom);
        }

        private void Place(Vector3 focus, Quaternion rotation, float distance)
        {
            cam.transform.position = focus - rotation * Vector3.forward * distance;
            cam.transform.rotation = rotation;
        }

        private bool BoardFits()
        {
            for (int i = 0; i < 8; i++)
            {
                var corner = new Vector3((i & 1) == 0 ? -4.6f : 4.6f, (i & 2) == 0 ? 0f : 1f, (i & 4) == 0 ? -4.6f : 4.6f);
                Vector3 v = cam.WorldToViewportPoint(corner);
                if (v.z <= 0 || v.x < 0.02f || v.x > 0.98f || v.y < 0.11f || v.y > 0.87f) return false;
            }
            return true;
        }
    }
}
