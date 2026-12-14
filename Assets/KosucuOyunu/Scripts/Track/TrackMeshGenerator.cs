using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace KosucuOyunu.Track
{
    /// <summary>
    /// Builds a mesh procedurally with the Mesh API by sweeping a 2D cross-section
    /// along a BezierSpline. Used for the running track (with curbs) and the lava rivers.
    /// Every profile edge gets its own vertices so the edges stay sharp (flat normals per edge).
    /// </summary>
    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
    public class TrackMeshGenerator : MonoBehaviour
    {
        public BezierSpline spline;

        [Tooltip("Distance between two cross-sections in metres.")]
        public float step = 2f;
        [Tooltip("Sideways offset of the strip centre from the spline.")]
        public float lateralOffset;
        public float width = 9f;
        public bool withCurbs = true;
        public float curbWidth = 0.6f;
        public float curbHeight = 0.35f;
        [Tooltip("How far the side walls reach down (hides the gap to the ground).")]
        public float skirtDepth = 0.6f;
        [Tooltip("Metres of track covered by one texture repeat along the length.")]
        public float uvMetresPerTile = 3f;
        [Tooltip("Height of a flat strip (no curbs) relative to the spline, e.g. lava below the road.")]
        public float surfaceHeight;

        /// <summary>One straight edge of the cross-section, in (sideways, up) coordinates.</summary>
        struct ProfileEdge
        {
            public Vector2 a, b;
            public float uA, uB;   // texture u at both ends
            public int submesh;    // 0 = surface, 1 = curbs/walls
        }

        public Mesh Build()
        {
            spline.Rebuild();
            List<ProfileEdge> profile = BuildProfile();

            int rings = Mathf.Max(2, Mathf.CeilToInt(spline.Length / step) + 1);
            var vertices = new List<Vector3>();
            var normals = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tangents = new List<Vector4>();
            var triangles = new[] { new List<int>(), new List<int>() };

            foreach (ProfileEdge edge in profile)
            {
                int start = vertices.Count;
                // Normal of the edge in profile space: the edge direction rotated by +90 degrees
                // (profile edges run left -> right, so this points away from the solid side).
                Vector2 dir = (edge.b - edge.a).normalized;
                Vector2 n2 = new Vector2(-dir.y, dir.x);

                for (int r = 0; r < rings; r++)
                {
                    float distance = Mathf.Min(r * step, spline.Length);
                    spline.GetFrame(distance, out Vector3 pos, out Vector3 fwd, out Vector3 right, out Vector3 up);
                    pos = transform.InverseTransformPoint(pos);
                    fwd = transform.InverseTransformDirection(fwd);
                    right = transform.InverseTransformDirection(right);
                    up = transform.InverseTransformDirection(up);

                    Vector3 normal = (right * n2.x + up * n2.y).normalized;
                    Vector3 edgeDir = (right * dir.x + up * dir.y).normalized;
                    float v = distance / uvMetresPerTile;

                    vertices.Add(pos + right * (lateralOffset + edge.a.x) + up * edge.a.y);
                    vertices.Add(pos + right * (lateralOffset + edge.b.x) + up * edge.b.y);
                    normals.Add(normal);
                    normals.Add(normal);
                    uvs.Add(new Vector2(edge.uA, v));
                    uvs.Add(new Vector2(edge.uB, v));
                    // Tangent points along +u (needed for normal mapping).
                    tangents.Add(new Vector4(edgeDir.x, edgeDir.y, edgeDir.z, 1f));
                    tangents.Add(new Vector4(edgeDir.x, edgeDir.y, edgeDir.z, 1f));
                }

                // Two triangles per quad between consecutive rings.
                for (int r = 0; r < rings - 1; r++)
                {
                    int i0 = start + r * 2;
                    int i1 = i0 + 1;
                    int i2 = i0 + 2;
                    int i3 = i0 + 3;
                    triangles[edge.submesh].AddRange(new[] { i0, i2, i1, i1, i2, i3 });
                }
            }

            var mesh = new Mesh { name = name + "_Procedural", indexFormat = IndexFormat.UInt32 };
            mesh.SetVertices(vertices);
            mesh.SetNormals(normals);
            mesh.SetTangents(tangents);
            mesh.SetUVs(0, uvs);
            mesh.subMeshCount = withCurbs ? 2 : 1;
            mesh.SetTriangles(triangles[0], 0);
            if (withCurbs) mesh.SetTriangles(triangles[1], 1);
            mesh.RecalculateBounds();

            GetComponent<MeshFilter>().sharedMesh = mesh;
            if (TryGetComponent(out MeshCollider meshCollider)) meshCollider.sharedMesh = mesh;
            return mesh;
        }

        /// <summary>Cross-section from left to right. The road surface spans u = 0..3 (one tile per lane).</summary>
        List<ProfileEdge> BuildProfile()
        {
            float h = width * 0.5f;
            var edges = new List<ProfileEdge>();
            if (!withCurbs)
            {
                edges.Add(new ProfileEdge
                {
                    a = new Vector2(-h, surfaceHeight), b = new Vector2(h, surfaceHeight), uA = 0f, uB = width / uvMetresPerTile
                });
                return edges;
            }

            float outer = h + curbWidth;
            float top = curbHeight;
            float bottom = -skirtDepth;
            void Add(float ax, float ay, float bx, float by, float uA, float uB, int sub) =>
                edges.Add(new ProfileEdge { a = new Vector2(ax, ay), b = new Vector2(bx, by), uA = uA, uB = uB, submesh = sub });

            Add(-outer, bottom, -outer, top, 0f, 0.3f, 1);   // left outer wall
            Add(-outer, top, -h, top, 0.3f, 0.5f, 1);         // left curb top
            Add(-h, top, -h, 0f, 0.5f, 0.6f, 1);              // left inner wall
            Add(-h, 0f, h, 0f, 0f, 3f, 0);                    // road surface (3 lanes)
            Add(h, 0f, h, top, 0.6f, 0.5f, 1);                // right inner wall
            Add(h, top, outer, top, 0.5f, 0.3f, 1);           // right curb top
            Add(outer, top, outer, bottom, 0.3f, 0f, 1);      // right outer wall
            return edges;
        }
    }
}
