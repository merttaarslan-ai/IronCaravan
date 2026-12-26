using UnityEngine;
using UnityEngine.Splines;

namespace IronCaravan.Runtime
{
    /// <summary>One railway line. Draws bed, sleepers and rails along its spline.</summary>
    [ExecuteAlways]
    [RequireComponent(typeof(SplineContainer), typeof(MeshFilter), typeof(MeshRenderer))]
    public sealed class LineView : MonoBehaviour
    {
        public const float YardLength = 45f; // straight track on both sides of a station
        private const int QuadsPerMetre = 3 + 5 + 3 + 3; // bed, sleeper with its ends, two rails

        [SerializeField] private int stationA;
        [SerializeField] private int stationB;
        [SerializeField] private bool isCanyon;
        [SerializeField] private bool drawsStationA = true;
        [SerializeField] private bool drawsStationB = true;
        [SerializeField] private Color bed = new Color(0.82f, 0.6f, 0.34f);
        [SerializeField] private Color sleeper = new Color(0.48f, 0.25f, 0.19f);
        [SerializeField] private Color rail = new Color(0.55f, 0.58f, 0.64f);

        private RailPath _path;
        private Mesh _mesh;

        public int StationA => stationA;
        public int StationB => stationB;
        public bool IsCanyon => isCanyon;

        public RailPath Path => _path ??= new RailPath(GetComponent<SplineContainer>().Spline, transform);

        private void OnEnable()
        {
            _path = null;
            BuildMesh();
        }

        private void OnDisable()
        {
            if (_mesh == null) return;
            if (Application.isPlaying) Destroy(_mesh); else DestroyImmediate(_mesh);
        }

        private void BuildMesh()
        {
            float start = drawsStationA ? -YardLength : YardLength;
            float end = Path.Length + (drawsStationB ? YardLength : -YardLength);
            int metres = 0, quads = 0;
            for (float d = start; d < end; d += 1f) metres++;
            var vertices = new Vector3[metres * QuadsPerMetre * 4];
            var colors = new Color[vertices.Length];
            var triangles = new int[metres * QuadsPerMetre * 6];

            for (float d = start; d < end; d += 1f)
            {
                float next = Mathf.Min(d + 1f, end);
                AddBar(d, next, -1.6f, 1.6f, 0f, 0.045f, bed, false);
                AddBar(d + 0.28f, d + 0.66f, -1.2f, 1.2f, 0.04f, 0.13f, sleeper, true);
                AddBar(d, next, -0.83f, -0.67f, 0.05f, 0.2f, rail, false);
                AddBar(d, next, 0.67f, 0.83f, 0.05f, 0.2f, rail, false);
            }

            _mesh = new Mesh { name = name, hideFlags = HideFlags.DontSave };
            _mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            _mesh.SetVertices(vertices);
            _mesh.SetColors(colors);
            _mesh.SetTriangles(triangles, 0);
            _mesh.RecalculateNormals();
            GetComponent<MeshFilter>().sharedMesh = _mesh;

            // A bar along the track: top and both sides, and its ends if they show
            void AddBar(float from, float to, float left, float right, float bottom, float top, Color color, bool ends)
            {
                Vector3 a = Point(from, left, top), b = Point(to, left, top), c = Point(to, right, top), e = Point(from, right, top);
                Vector3 down = Vector3.up * (bottom - top);
                AddQuad(a, b, c, e, color);
                AddQuad(a + down, b + down, b, a, color);
                AddQuad(c + down, e + down, e, c, color);
                if (!ends) return;
                AddQuad(e + down, a + down, a, e, color);
                AddQuad(b + down, c + down, c, b, color);
            }

            void AddQuad(Vector3 p, Vector3 q, Vector3 r, Vector3 s, Color color)
            {
                int i = quads * 4, t = quads * 6;
                quads++;
                vertices[i] = p; vertices[i + 1] = q; vertices[i + 2] = r; vertices[i + 3] = s;
                for (int k = 0; k < 4; k++) colors[i + k] = color.linear;
                triangles[t] = i; triangles[t + 1] = i + 1; triangles[t + 2] = i + 2;
                triangles[t + 3] = i; triangles[t + 4] = i + 2; triangles[t + 5] = i + 3;
            }
        }

        private Vector3 Point(float distance, float side, float height)
        {
            Path.Sample(distance, false, out Vector3 p, out Vector3 forward);
            return transform.InverseTransformPoint(p + Vector3.Cross(Vector3.up, forward) * side + Vector3.up * height);
        }
    }
}
