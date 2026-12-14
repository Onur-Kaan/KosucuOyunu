using KosucuOyunu.Core;
using UnityEngine;

namespace KosucuOyunu.Gameplay
{
    /// <summary>
    /// Something the runner must avoid. Breakable obstacles (crates) can be shot with a raycast:
    /// they then turn into a dynamic Rigidbody, get an impulse and fall under gravity.
    /// </summary>
    public class Obstacle : MonoBehaviour
    {
        public bool breakable;
        public int bonusPoints = 25;
        public float impulse = 14f;

        public static ParticleSystem BreakEffect;   // shared burst effect, assigned by the scene

        bool broken;
        Rigidbody body;

        /// <summary>Broken crates fly away and can no longer hurt the runner.</summary>
        public bool IsDangerous => !broken;

        void Awake()
        {
            body = GetComponent<Rigidbody>();
        }

        public void Break(Vector3 hitPoint, Vector3 shotDirection)
        {
            if (!breakable || broken) return;
            broken = true;

            // Switch from kinematic to simulated physics and push it away from the shot.
            body.isKinematic = false;
            body.useGravity = true;
            Vector3 push = (shotDirection.normalized + Vector3.up * 0.6f) * impulse;
            body.AddForceAtPosition(push, hitPoint, ForceMode.Impulse);
            body.AddTorque(Random.insideUnitSphere * impulse, ForceMode.Impulse);

            if (BreakEffect != null)
            {
                BreakEffect.transform.position = hitPoint;
                BreakEffect.Emit(30);
            }
            GameManager.Instance.AddBonus(bonusPoints);
            Destroy(gameObject, 4f);
        }

        /// <summary>Physics collision event: play a thud when a flying crate hits the ground or another object.</summary>
        void OnCollisionEnter(Collision collision)
        {
            if (broken && collision.relativeVelocity.magnitude > 3f)
                AudioManager.Play(Sfx.Thud, Mathf.Clamp01(collision.relativeVelocity.magnitude / 15f));
        }
    }
}
