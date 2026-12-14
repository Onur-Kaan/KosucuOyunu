using KosucuOyunu.Core;
using KosucuOyunu.Player;
using UnityEngine;

namespace KosucuOyunu.CameraRig
{
    /// <summary>
    /// Third-person follow camera built by hand from vectors (no Cinemachine / LookAt component):
    ///  - position: behind and above the runner, in the track's frame;
    ///  - orientation: an orthonormal basis made with cross products, turned into a quaternion;
    ///  - a dot product measures how far the view lags behind the track direction to speed up the catch-up.
    /// Also changes the projection at runtime: FOV grows with speed, and C toggles a
    /// top-down orthographic view.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public class FollowCamera : MonoBehaviour
    {
        public RunnerController target;
        public float distance = 7.5f;
        public float height = 3.6f;
        public float lookAhead = 6f;
        public float positionSharpness = 8f;
        public float baseRotationSharpness = 6f;

        [Header("Projection")]
        public float minFov = 60f;
        public float maxFov = 78f;
        public float orthographicSize = 16f;
        public float topDownHeight = 40f;

        Camera cam;
        bool topDown;

        void Awake() => cam = GetComponent<Camera>();

        void LateUpdate()
        {
            if (GameInput.ToggleCamera.WasPressedThisFrame()) topDown = !topDown;

            Vector3 forward = target.TrackForward;
            Vector3 up = Vector3.up;
            Vector3 focus = target.transform.position + forward * lookAhead;

            Vector3 desiredPosition = topDown
                ? target.transform.position + up * topDownHeight
                : target.transform.position - forward * distance + up * height;

            float dt = Time.deltaTime;
            transform.position = Vector3.Lerp(transform.position, desiredPosition, 1f - Mathf.Exp(-positionSharpness * dt));

            // Build the view basis by hand: viewForward from camera to focus point,
            // right = up x forward, trueUp = forward x right.
            Vector3 viewForward = topDown ? Vector3.down : (focus - transform.position).normalized;
            Vector3 upHint = topDown ? forward : Vector3.up;
            Vector3 right = Vector3.Cross(upHint, viewForward).normalized;
            Vector3 trueUp = Vector3.Cross(viewForward, right);
            Quaternion desiredRotation = Quaternion.LookRotation(viewForward, trueUp);

            // dot = 1 when the camera already looks the right way; the bigger the lag, the faster we turn.
            float alignment = Vector3.Dot(transform.forward, viewForward);
            float sharpness = baseRotationSharpness * (1f + 4f * (1f - Mathf.Clamp01(alignment)));
            transform.rotation = Quaternion.Slerp(transform.rotation, desiredRotation, 1f - Mathf.Exp(-sharpness * dt));

            // Projection: perspective with speed-dependent FOV, or orthographic top-down.
            cam.orthographic = topDown;
            cam.orthographicSize = orthographicSize;
            cam.fieldOfView = Mathf.Lerp(cam.fieldOfView, Mathf.Lerp(minFov, maxFov, target.Speed01), 1f - Mathf.Exp(-3f * dt));
        }

        /// <summary>Places the camera at its follow position immediately (used after the intro).</summary>
        public void SnapToTarget()
        {
            Vector3 forward = target.TrackForward;
            transform.position = target.transform.position - forward * distance + Vector3.up * height;
            transform.rotation = Quaternion.LookRotation(target.transform.position + forward * lookAhead - transform.position);
        }
    }
}
