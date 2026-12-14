using System.Collections.Generic;
using UnityEngine;

namespace KosucuOyunu.Track
{
    /// <summary>
    /// A chain of cubic Bezier segments evaluated with our own De Casteljau implementation.
    /// Points are stored in local space as: P0, H0out, H1in, P1, H1out, H2in, P2, ...
    /// An arc-length lookup table lets gameplay move along the curve at a constant speed
    /// (the raw Bezier parameter t is not proportional to distance).
    /// </summary>
    public class BezierSpline : MonoBehaviour
    {
        [Tooltip("Anchors and handles in local space: P0, H0out, H1in, P1, H1out, ...")]
        public List<Vector3> points = new List<Vector3>();

        [SerializeField, Min(4)] int samplesPerSegment = 64;

        float[] cumulativeLength;   // arc length at each sample
        float[] sampleParameter;    // global parameter u at each sample

        public int SegmentCount => Mathf.Max(0, (points.Count - 1) / 3);
        public float Length { get; private set; }

        void Awake() => Rebuild();

        /// <summary>De Casteljau: repeated linear interpolation between control points.</summary>
        public static Vector3 DeCasteljau(Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3, float t)
        {
            Vector3 a = Vector3.Lerp(p0, p1, t);
            Vector3 b = Vector3.Lerp(p1, p2, t);
            Vector3 c = Vector3.Lerp(p2, p3, t);
            Vector3 ab = Vector3.Lerp(a, b, t);
            Vector3 bc = Vector3.Lerp(b, c, t);
            return Vector3.Lerp(ab, bc, t);
        }

        /// <summary>First derivative of a cubic Bezier (direction of travel).</summary>
        public static Vector3 Derivative(Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3, float t)
        {
            float u = 1f - t;
            return 3f * u * u * (p1 - p0) + 6f * u * t * (p2 - p1) + 3f * t * t * (p3 - p2);
        }

        /// <summary>Global parameter u in [0, SegmentCount] -> segment index and local t.</summary>
        void Split(float u, out int segment, out float t)
        {
            u = Mathf.Clamp(u, 0f, SegmentCount);
            segment = Mathf.Min(Mathf.FloorToInt(u), SegmentCount - 1);
            t = u - segment;
        }

        public Vector3 GetLocalPoint(float u)
        {
            Split(u, out int s, out float t);
            int i = s * 3;
            return DeCasteljau(points[i], points[i + 1], points[i + 2], points[i + 3], t);
        }

        public Vector3 GetLocalTangent(float u)
        {
            Split(u, out int s, out float t);
            int i = s * 3;
            return Derivative(points[i], points[i + 1], points[i + 2], points[i + 3], t).normalized;
        }

        /// <summary>Samples the curve and stores cumulative chord length (arc-length table).</summary>
        public void Rebuild()
        {
            if (SegmentCount == 0) { Length = 0f; return; }
            int count = SegmentCount * samplesPerSegment + 1;
            cumulativeLength = new float[count];
            sampleParameter = new float[count];
            Vector3 previous = GetLocalPoint(0f);
            for (int i = 1; i < count; i++)
            {
                float u = (float)i / samplesPerSegment;
                Vector3 p = GetLocalPoint(u);
                cumulativeLength[i] = cumulativeLength[i - 1] + Vector3.Distance(previous, p);
                sampleParameter[i] = u;
                previous = p;
            }
            Length = cumulativeLength[count - 1];
        }

        /// <summary>Converts a distance along the curve to the Bezier parameter (binary search + lerp).</summary>
        public float DistanceToParameter(float distance)
        {
            if (cumulativeLength == null) Rebuild();
            distance = Mathf.Clamp(distance, 0f, Length);
            int lo = 0, hi = cumulativeLength.Length - 1;
            while (hi - lo > 1)
            {
                int mid = (lo + hi) / 2;
                if (cumulativeLength[mid] < distance) lo = mid; else hi = mid;
            }
            float span = cumulativeLength[hi] - cumulativeLength[lo];
            float k = span > 1e-5f ? (distance - cumulativeLength[lo]) / span : 0f;
            return Mathf.Lerp(sampleParameter[lo], sampleParameter[hi], k);
        }

        /// <summary>
        /// World-space frame at a distance: forward = curve tangent,
        /// right = up x forward (cross product), up = forward x right.
        /// </summary>
        public void GetFrame(float distance, out Vector3 position, out Vector3 forward, out Vector3 right, out Vector3 up)
        {
            float u = DistanceToParameter(distance);
            position = transform.TransformPoint(GetLocalPoint(u));
            forward = transform.TransformDirection(GetLocalTangent(u)).normalized;
            right = Vector3.Cross(Vector3.up, forward).normalized;
            up = Vector3.Cross(forward, right);
        }

        void OnDrawGizmos()
        {
            if (SegmentCount == 0) return;
            Gizmos.color = Color.yellow;
            Vector3 prev = transform.TransformPoint(GetLocalPoint(0f));
            int steps = SegmentCount * 16;
            for (int i = 1; i <= steps; i++)
            {
                Vector3 p = transform.TransformPoint(GetLocalPoint((float)i / 16));
                Gizmos.DrawLine(prev, p);
                prev = p;
            }
        }
    }
}
