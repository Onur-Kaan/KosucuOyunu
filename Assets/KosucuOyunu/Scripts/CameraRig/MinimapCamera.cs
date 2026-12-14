using UnityEngine;

namespace KosucuOyunu.CameraRig
{
    /// <summary>Orthographic top-down camera that renders into a Render Texture shown as the HUD minimap.</summary>
    [RequireComponent(typeof(Camera))]
    public class MinimapCamera : MonoBehaviour
    {
        public Transform target;
        public float height = 60f;

        void LateUpdate()
        {
            Vector3 p = target.position;
            transform.SetPositionAndRotation(new Vector3(p.x, p.y + height, p.z),
                Quaternion.LookRotation(Vector3.down, target.forward));
        }
    }
}
