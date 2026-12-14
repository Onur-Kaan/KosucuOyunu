using KosucuOyunu.Core;
using UnityEngine;

namespace KosucuOyunu.Gameplay
{
    /// <summary>
    /// Scripted per-frame transform: the coin is moved (bob), rotated (spin) and scaled (pulse)
    /// every frame, always scaled by Time.deltaTime so the motion is frame-rate independent.
    /// </summary>
    public class Coin : MonoBehaviour
    {
        public float spinDegreesPerSecond = 180f;
        public float bobHeight = 0.25f;
        public float bobFrequency = 2f;
        public float pulseAmount = 0.12f;

        public static ParticleSystem SparkleEffect;   // shared burst effect, assigned by the scene

        Vector3 baseLocalPosition;
        Vector3 baseScale;
        float phase;

        void Start()
        {
            baseLocalPosition = transform.localPosition;
            baseScale = transform.localScale;
            phase = Random.value * Mathf.PI * 2f;   // so neighbouring coins do not move in lock-step
        }

        void Update()
        {
            phase += Time.deltaTime * bobFrequency * Mathf.PI * 2f;

            // Translate: bob up and down along the parent's up axis.
            transform.localPosition = baseLocalPosition + Vector3.up * (Mathf.Sin(phase) * bobHeight);
            // Rotate: spin around the world up axis.
            transform.Rotate(Vector3.up, spinDegreesPerSecond * Time.deltaTime, Space.World);
            // Scale: gentle pulse.
            transform.localScale = baseScale * (1f + Mathf.Sin(phase * 2f) * pulseAmount);
        }

        public void Collect()
        {
            if (SparkleEffect != null)
            {
                SparkleEffect.transform.position = transform.position;
                SparkleEffect.Emit(24);
            }
            GameManager.Instance.AddCoin();
            gameObject.SetActive(false);
        }
    }
}
