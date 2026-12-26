using System.Collections.Generic;
using System.IO;
using IronCaravan.Runtime;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace IronCaravan.Editor
{
    /// <summary>The ground: hills, rivers, the sea and a lake. It is always flat where the track runs.</summary>
    public static partial class GreyboxBuilder
    {
        private const float WaterLevel = -1.65f;

        /// <summary>The look of the country around each city, in the order of Stations.</summary>
        private static readonly (string ground, string leaf, string pine, string roof, string rock, float hills)[] Regions =
        {
            ("f2c063", "e0702f", "2f8a72", "d8502c", "a99ab0", 0.8f), // Ironford: steppe in autumn
            ("f7e0ae", "62b08c", "3f9c86", "2f7f8c", "c9bcc4", 0.5f), // Saltwick: pale coast
            ("a9c95f", "5da548", "2b7d5a", "3d6fa5", "a99ab0", 1.0f), // Whitebrook: green forest
            ("e6a77c", "c8452f", "4a7d5c", "6a5a86", "c98a76", 1.5f), // Stonewell: clay and quarries
            ("e98f52", "ecb93c", "7d9a4c", "c9912a", "d0644a", 1.2f), // Windcliff: red canyon land
            ("dfe9f2", "a5cbdc", "f2f8fb", "d93a2f", "b3c0d8", 1.6f)  // Skyhaven: snow
        };

        // A river crosses the line about there. Each crossing gets a bridge.
        private static readonly (int line, float at)[] Rivers =
            { (0, 0.22f), (1, 0.38f), (3, 0.27f), (4, 0.27f), (5, 0.27f), (6, 0.27f), (7, 0.28f) };

        // The sea runs beside these stretches: line, from, to, side (+1 right)
        private static readonly (int line, float from, float to, int side)[] Coasts = { (0, 0.52f, 0.86f, 1), (2, 0.16f, 0.44f, 1) };

        private static Color Hex(string html) => ColorUtility.TryParseHtmlString("#" + html, out Color c) ? c : Color.magenta;

        private sealed class Country
        {
            private const float Tile = 40, Step = 2f;

            private struct Spot { public Vector3 At, Right; public int Line; public float Share; }

            private readonly List<Spot> _track = new List<Spot>();
            private readonly List<(Vector3 at, float radius)> _flats = new List<(Vector3, float)>();
            private readonly Vector3 _lake;

            public readonly List<(Vector3 at, Vector3 forward)> Crossings = new List<(Vector3, Vector3)>();

            public Country(LineView[] lines)
            {
                for (int i = 0; i < lines.Length; i++)
                {
                    RailPath path = lines[i].Path;
                    for (float d = -LineView.YardLength; d < path.Length + LineView.YardLength; d += 2f)
                    {
                        path.Sample(d, false, out Vector3 p, out Vector3 forward);
                        _track.Add(new Spot { At = p, Right = Vector3.Cross(Vector3.up, forward), Line = i, Share = d / path.Length });
                    }
                }
                for (int s = 0; s < Stations.Length; s++) _flats.Add((Position(s), 92));
                foreach (var site in Sites) _flats.Add((Beside(lines[site.line], site.at, 22), 62));
                foreach (var (line, at, side) in Villages) _flats.Add((Beside(lines[line], at, side * 33), 46));
                foreach (var (line, at) in Rivers) Crossings.Add(Straightest(lines[line].Path, at));

                Vector3 across = Vector3.Cross(Vector3.up, Heading(5));
                _lake = Position(5) + across * Mathf.Sign(Vector3.Dot(across, new Vector3(1, 0, 1))) * 78;
            }

            private static Vector3 Beside(LineView line, float at, float offset)
            {
                line.Path.Sample(line.Path.Length * at, false, out Vector3 p, out Vector3 forward);
                return p + Vector3.Cross(Vector3.up, forward) * offset;
            }

            /// <summary>A bridge is straight, so it looks for the spot nearby where the track bends least.</summary>
            private static (Vector3, Vector3) Straightest(RailPath path, float around)
            {
                float best = float.MaxValue, chosen = 0, middle = path.Length * around;
                for (float d = middle - 44; d <= middle + 44; d += 2)
                {
                    path.Sample(d - 8, false, out _, out Vector3 before);
                    path.Sample(d + 8, false, out _, out Vector3 after);
                    float bend = Vector3.Angle(before, after) + Mathf.Abs(d - middle) * 0.02f;
                    if (bend < best) (best, chosen) = (bend, d);
                }
                if (best > 9) Debug.LogWarning("The track bends " + best + " degrees under a bridge");
                path.Sample(chosen, false, out Vector3 p, out Vector3 forward);
                return (p, forward);
            }

            private static float Smooth(float t)
            {
                t = Mathf.Clamp01(t);
                return t * t * (3 - 2 * t);
            }

            private Spot Nearest(Vector3 p, out float distance)
            {
                Spot best = default;
                float least = float.MaxValue;
                foreach (Spot s in _track)
                {
                    float x = s.At.x - p.x, z = s.At.z - p.z, d = x * x + z * z;
                    if (d < least) (least, best) = (d, s);
                }
                distance = Mathf.Sqrt(least);
                return best;
            }

            /// <summary>0 on land, 1 in the middle of the water.</summary>
            private float Wet(Vector3 p, Spot near, float distance)
            {
                float wet = 0;
                float bridged = 0;
                foreach (var (at, forward) in Crossings)
                {
                    float along = Vector3.Dot(p - at, Vector3.Cross(Vector3.up, forward)), away = Mathf.Abs(along);
                    if (away > 115) continue;
                    bridged = Mathf.Max(bridged, Smooth((18 - Vector3.Distance(p, at)) / 7));
                    float bend = 11 * Mathf.Sin(along * 0.05f + at.x) * Smooth((away - 9) / 25);
                    float middle = Mathf.Abs(Vector3.Dot(p - at, forward) - bend);
                    float width = Mathf.Lerp(1, 0.2f, Smooth((away - 75) / 40)); // a spring on both ends
                    wet = Mathf.Max(wet, Smooth(1 - (middle - 2.6f * width) / (4.2f * width)) * Smooth((115 - away) / 15));
                }
                // Rivers dry out before they reach the streets of a town
                wet *= Smooth((Vector3.Distance(p, Position(NearestStation(p))) - 68) / 16);
                foreach (var (at, radius) in _flats)
                    if (radius < 90) wet *= Smooth((Vector3.Distance(at, p) - radius * 0.55f) / 14);
                wet = Mathf.Clamp01(wet * 1.3f - 0.3f); // what is left of a dried river is not worth a puddle
                foreach (var (line, from, to, side) in Coasts)
                {
                    if (near.Line != line || near.Share < from || near.Share > to) continue;
                    float offset = Vector3.Dot(p - near.At, near.Right) * side;
                    float end = Smooth(Mathf.Min(near.Share - from, to - near.Share) / 0.09f);
                    float shore = 17 + 3 * Mathf.Sin(near.Share * 60) + 70 * (1 - end);
                    wet = Mathf.Max(wet, Smooth((offset - shore) / 7) * Smooth((135 - offset) / 12));
                }
                float rim = 40 + 5 * Mathf.Sin(Mathf.Atan2(p.x - _lake.x, p.z - _lake.z) * 3);
                wet = Mathf.Max(wet, Smooth((rim - Vector3.Distance(p, _lake)) / 8));
                return wet * Mathf.Lerp(Smooth((distance - 6) / 5), 1, bridged); // never under a track without a bridge
            }

            public float Height(Vector3 p)
            {
                p.y = 0;
                Spot near = Nearest(p, out float distance);
                float wet = Wet(p, near, distance);

                float hill = Mathf.Max(0, Mathf.PerlinNoise(p.x * 0.021f + 90, p.z * 0.021f + 90) - 0.34f) * 26;
                hill *= Regions[NearestStation(p)].hills * Smooth((distance - 11) / 26) * (1 - Smooth((distance - 62) / 18));
                foreach (var (at, radius) in _flats) hill *= Smooth((Vector3.Distance(at, p) - radius) / 24);
                // On the side of the camera a hill must stay below the line of sight to the rails
                if (Vector3.Dot(p - near.At, new Vector3(1, 0, 1)) < 0) hill = Mathf.Min(hill, Mathf.Max(0, distance - 11) * 0.3f);
                foreach (var (at, forward) in Crossings)
                    if (Vector3.Distance(at, p) < 125) hill *= Smooth((Mathf.Abs(Vector3.Dot(p - at, forward)) - 14) / 16);
                return hill * (1 - wet) - 3.5f * wet;
            }

            private static Color Tone(Vector3 p)
            {
                float total = 0;
                Color sum = Color.clear;
                for (int i = 0; i < Stations.Length; i++)
                {
                    float w = Mathf.Pow(100 / (1 + Vector3.Distance(p, Position(i))), 9); // nearly one region, with a soft border
                    total += w;
                    sum += Hex(Regions[i].ground).linear * w;
                }
                return sum / total;
            }

            // ---------- Meshes ----------

            public void Build(Transform world)
            {
                string file = Root + "Art/World/Land.asset";
                Directory.CreateDirectory(Root + "Art/World");
                AssetDatabase.DeleteAsset(file);
                AssetDatabase.CreateAsset(new Mesh { name = "Land" }, file); // the pieces are kept inside this one
                Transform group = Group(world, "Land");
                Material land = Surface("Ground"), water = Surface("Water");

                for (float x = -560; x < 760; x += Tile)
                    for (float z = -600; z < 700; z += Tile)
                    {
                        var corner = new Vector3(x, 0, z);
                        Nearest(corner + new Vector3(Tile / 2, 0, Tile / 2), out float away);
                        if (away < 330) Chunk(group, corner, away < 175 ? Step : Tile, land, water, file);
                    }
            }

            private void Chunk(Transform group, Vector3 corner, float step, Material land, Material water, string file)
            {
                int n = Mathf.RoundToInt(Tile / step);
                float[,] heights = null;
                if (step < Tile)
                {
                    heights = new float[n + 3, n + 3]; // one more on each side, for the normals
                    bool flat = true;
                    for (int i = 0; i < n + 3; i++)
                        for (int j = 0; j < n + 3; j++)
                        {
                            heights[i, j] = Height(corner + new Vector3((i - 1) * step, 0, (j - 1) * step));
                            flat &= Mathf.Abs(heights[i, j]) < 0.001f;
                        }
                    if (flat) heights = null;
                }
                if (heights == null) // flat country needs only a coarse grid, for the colours
                {
                    step = 10;
                    n = Mathf.RoundToInt(Tile / step);
                    heights = new float[n + 3, n + 3];
                }

                var vertices = new List<Vector3>();
                var normals = new List<Vector3>();
                var colors = new List<Color>();
                var uv = new List<Vector2>();
                var dry = new List<int>();
                var wet = new List<int>();
                for (int i = 0; i <= n; i++)
                    for (int j = 0; j <= n; j++)
                    {
                        Vector3 p = corner + new Vector3(i * step, heights[i + 1, j + 1], j * step);
                        vertices.Add(p);
                        normals.Add(new Vector3(heights[i, j + 1] - heights[i + 2, j + 1], 2 * step, heights[i + 1, j] - heights[i + 1, j + 2]).normalized);
                        colors.Add(Tone(p));
                        uv.Add(new Vector2(p.y, 0)); // the water shader reads the depth from here
                        if (i == n || j == n) continue;
                        int a = i * (n + 1) + j;
                        int[] quad = { a, a + 1, a + n + 2, a, a + n + 2, a + n + 1 };
                        dry.AddRange(quad);
                        float lowest = Mathf.Min(heights[i + 1, j + 1], heights[i + 2, j + 1], heights[i + 1, j + 2], heights[i + 2, j + 2]);
                        if (lowest < WaterLevel) wet.AddRange(quad);
                    }
                Show(group, "Ground", land, vertices, normals, colors, uv, dry, file);
                if (wet.Count == 0) return;
                for (int i = 0; i < vertices.Count; i++)
                {
                    vertices[i] = new Vector3(vertices[i].x, WaterLevel, vertices[i].z);
                    normals[i] = Vector3.up;
                }
                Show(group, "Water", water, vertices, normals, colors, uv, wet, file);
            }

            private static void Show(Transform group, string name, Material material, List<Vector3> vertices, List<Vector3> normals,
                List<Color> colors, List<Vector2> uv, List<int> triangles, string file)
            {
                var mesh = new Mesh { name = name };
                mesh.SetVertices(vertices);
                mesh.SetNormals(normals);
                mesh.SetColors(colors);
                mesh.SetUVs(0, uv);
                mesh.SetTriangles(triangles, 0);
                mesh.Optimize();
                AssetDatabase.AddObjectToAsset(mesh, file);
                var go = new GameObject(name);
                go.transform.SetParent(group, false);
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                var renderer = go.AddComponent<MeshRenderer>();
                renderer.sharedMaterial = material;
                renderer.shadowCastingMode = ShadowCastingMode.Off; // the hills are too gentle to need it
                go.layer = LayerMask.NameToLayer(name); // riders look for the ground below them
                go.AddComponent<MeshCollider>().sharedMesh = mesh;
            }

            private static Material Surface(string shader)
            {
                string path = Root + "Art/World/" + shader + ".mat";
                var material = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (material != null) return material;
                material = new Material(Shader.Find("Iron Caravan/" + shader));
                AssetDatabase.CreateAsset(material, path);
                return material;
            }
        }
    }
}
