using UnityEngine;

namespace KosucuOyunu.Gameplay
{
    /// <summary>
    /// Transform hierarchy demo: Tower (parent) -> Rotor (child) -> Lantern (grandchild).
    /// The rotor only spins in its own LOCAL space, yet the lantern travels on a circle in WORLD space,
    /// because its world matrix is Tower * Rotor * Lantern.
    /// </summary>
    public class Windmill : MonoBehaviour
    {
        public Transform rotor;
        public Transform lantern;
        public float rotorDegreesPerSecond = 45f;

        /// <summary>The windmill shown in the debug panel.</summary>
        public static Windmill Showcase;

        public Vector3 LanternLocalPosition => lantern.localPosition;
        public Vector3 LanternWorldPosition => lantern.position;

        void Awake()
        {
            if (Showcase == null) Showcase = this;
        }

        void OnDestroy()
        {
            if (Showcase == this) Showcase = null;
        }

        void Update()
        {
            rotor.Rotate(0f, 0f, rotorDegreesPerSecond * Time.deltaTime, Space.Self);
        }
    }
}
