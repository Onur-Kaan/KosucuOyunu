using KosucuOyunu.Core;
using KosucuOyunu.Gameplay;
using KosucuOyunu.Track;
using UnityEngine;

namespace KosucuOyunu.Player
{
    /// <summary>
    /// Moves the runner along the Bezier track: constant arc-length speed, three lanes,
    /// a gravity-based jump and a quaternion-smoothed lean. Drives the Animator blend tree.
    /// The kinematic Rigidbody + trigger capsule lets us receive OnTriggerEnter from coins and obstacles.
    /// </summary>
    [RequireComponent(typeof(Rigidbody), typeof(CapsuleCollider))]
    public class RunnerController : MonoBehaviour
    {
        static readonly int SpeedParam = Animator.StringToHash("Speed");
        static readonly int GroundedParam = Animator.StringToHash("Grounded");
        static readonly int JumpParam = Animator.StringToHash("Jump");
        static readonly int DeadParam = Animator.StringToHash("Dead");

        public BezierSpline spline;
        public Animator animator;
        public ParticleSystem dustTrail;

        [Header("Speed (m/s)")]
        public float startSpeed = 13f;
        public float maxSpeed = 24f;
        public float acceleration = 0.25f;

        [Header("Lanes")]
        public float laneWidth = 3f;
        public float laneChangeTime = 0.12f;

        [Header("Jump")]
        public float jumpHeight = 2.2f;
        public float gravityScale = 2.5f;

        [Header("Lean")]
        public float maxLeanDegrees = 14f;
        public float rotationSharpness = 12f;

        public float Distance { get; private set; } = 4f;
        public float Speed { get; private set; }
        /// <summary>0 at start speed, 1 at max speed; used for the camera FOV.</summary>
        public float Speed01 => Mathf.InverseLerp(startSpeed, maxSpeed, Speed);
        public Vector3 TrackForward { get; private set; } = Vector3.forward;
        public Vector3 TrackUp { get; private set; } = Vector3.up;

        int lane;                 // -1, 0, 1
        float lateral;            // current sideways offset in metres
        float lateralVelocity;    // used by SmoothDamp
        float height;             // height above the track surface
        float verticalVelocity;
        bool running;
        bool dead;

        bool Grounded => height <= 0f;

        void Start()
        {
            PlaceOnTrack(0f);
            animator.SetFloat(SpeedParam, 0f);
        }

        public void StartRunning()
        {
            running = true;
            Speed = startSpeed;
        }

        public void StopRunning()
        {
            running = false;
            Speed = 0f;
            animator.SetFloat(SpeedParam, 0f);
            dustTrail.Stop();
        }

        public void Die()
        {
            dead = true;
            StopRunning();
            animator.SetBool(DeadParam, true);
        }

        void Update()
        {
            if (dead) return;
            if (running && GameManager.Instance.State == GameState.Playing)
            {
                ReadInput();
                Speed = Mathf.Min(maxSpeed, Speed + acceleration * Time.deltaTime);
                Distance += Speed * Time.deltaTime;
                if (Distance >= spline.Length - 1f) GameManager.Instance.Finish();
            }

            UpdateJump(Time.deltaTime);
            PlaceOnTrack(Time.deltaTime);
            UpdateAnimation();
        }

        void ReadInput()
        {
            if (GameInput.Left.WasPressedThisFrame()) lane = Mathf.Max(-1, lane - 1);
            if (GameInput.Right.WasPressedThisFrame()) lane = Mathf.Min(1, lane + 1);
            if (GameInput.Jump.WasPressedThisFrame() && Grounded)
            {
                // v = sqrt(2 g h) gives exactly the wanted apex height.
                float g = -Physics.gravity.y * gravityScale;
                verticalVelocity = Mathf.Sqrt(2f * g * jumpHeight);
                animator.SetTrigger(JumpParam);
                AudioManager.Play(Sfx.Jump, 0.6f);
            }
        }

        void UpdateJump(float dt)
        {
            if (Grounded && verticalVelocity <= 0f) { height = 0f; verticalVelocity = 0f; return; }
            verticalVelocity += Physics.gravity.y * gravityScale * dt;
            height = Mathf.Max(0f, height + verticalVelocity * dt);
        }

        void PlaceOnTrack(float dt)
        {
            spline.GetFrame(Distance, out Vector3 pos, out Vector3 forward, out Vector3 right, out Vector3 up);
            TrackForward = forward;
            TrackUp = up;

            lateral = Mathf.SmoothDamp(lateral, lane * laneWidth, ref lateralVelocity, laneChangeTime);
            transform.position = pos + right * lateral + up * height;

            // Target orientation: face along the track, roll into the lane change.
            float lean = Mathf.Clamp(-lateralVelocity / (laneWidth / laneChangeTime), -1f, 1f) * maxLeanDegrees;
            Quaternion target = Quaternion.LookRotation(forward, up) * Quaternion.AngleAxis(lean, Vector3.forward);

            // Slerp interpolates on the unit-quaternion sphere: no gimbal lock, constant angular speed.
            float t = dt <= 0f ? 1f : 1f - Mathf.Exp(-rotationSharpness * dt);
            transform.rotation = Quaternion.Slerp(transform.rotation, target, t);
        }

        void UpdateAnimation()
        {
            // Blend tree: 0 = idle, 0.5 = run, 1 = sprint.
            float blend = running ? Mathf.Lerp(0.5f, 1f, Speed01) : 0f;
            animator.SetFloat(SpeedParam, blend, 0.15f, Time.deltaTime);
            animator.SetBool(GroundedParam, Grounded);

            bool dust = running && Grounded;
            if (dust && !dustTrail.isEmitting) dustTrail.Play();
            else if (!dust && dustTrail.isEmitting) dustTrail.Stop();
        }

        void OnTriggerEnter(Collider other)
        {
            if (dead || !running) return;

            Coin coin = other.GetComponentInParent<Coin>();
            if (coin != null) { coin.Collect(); return; }

            Obstacle obstacle = other.GetComponentInParent<Obstacle>();
            if (obstacle != null && obstacle.IsDangerous) GameManager.Instance.GameOver();
        }
    }
}
