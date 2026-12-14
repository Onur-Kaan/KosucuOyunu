using KosucuOyunu.Core;
using UnityEngine;

namespace KosucuOyunu.Gameplay
{
    /// <summary>
    /// Mouse click -> Physics.Raycast from the camera through the cursor.
    /// A breakable obstacle under the cursor gets knocked away; a short laser line shows the shot.
    /// </summary>
    public class Shooter : MonoBehaviour
    {
        public Camera viewCamera;
        public Transform muzzle;            // where the laser starts (the runner's hand)
        public LineRenderer laser;
        public float maxDistance = 90f;
        public float cooldown = 0.35f;
        public LayerMask hitMask = ~0;

        float nextShotTime;
        float laserHideTime;

        void Update()
        {
            if (laser.enabled && Time.time > laserHideTime) laser.enabled = false;
            if (GameManager.Instance.State != GameState.Playing) return;
            if (!GameInput.Fire.WasPressedThisFrame() || Time.time < nextShotTime) return;

            nextShotTime = Time.time + cooldown;
            Ray ray = viewCamera.ScreenPointToRay(GameInput.PointerPosition);
            Vector3 end = ray.origin + ray.direction * maxDistance;

            if (Physics.Raycast(ray, out RaycastHit hit, maxDistance, hitMask, QueryTriggerInteraction.Ignore))
            {
                end = hit.point;
                Obstacle obstacle = hit.collider.GetComponentInParent<Obstacle>();
                if (obstacle != null) obstacle.Break(hit.point, ray.direction);
            }

            AudioManager.Play(Sfx.Shoot, 0.5f);
            laser.SetPosition(0, muzzle.position);
            laser.SetPosition(1, end);
            laser.enabled = true;
            laserHideTime = Time.time + 0.08f;
        }
    }
}
