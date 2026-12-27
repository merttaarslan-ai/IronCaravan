using System;
using System.Collections.Generic;
using System.IO;
using IronCaravan.Runtime;
using UnityEditor;
using UnityEngine;

namespace IronCaravan.Editor
{
    /// <summary>Rocks, trees, cities and villages. Nothing here affects the rules of the game.</summary>
    public static partial class GreyboxBuilder
    {
        private sealed class Models
        {
            public GameObject[] Houses, Pines, LeafTrees, Boulders;
            public GameObject Bush, Barn, Well, Grass, Pole, Station, Factory, SaltPile, WaterTower, Windmill, Pier, Boat, Silo, Cabin, Lamp, Sheep, Fence, Bridge;
        }

        /// <summary>What grows or lies around a city: share of pines, leaf trees, boulders; the rest is bushes.</summary>
        private static readonly (float pine, float leaf, float rock)[] Land =
        {
            (0.10f, 0.35f, 0.30f), // Ironford
            (0.00f, 0.10f, 0.40f), // Saltwick
            (0.60f, 0.25f, 0.10f), // Whitebrook
            (0.15f, 0.45f, 0.20f), // Stonewell
            (0.00f, 0.12f, 0.65f),  // Windcliff
            (0.40f, 0.35f, 0.15f)  // Skyhaven
        };

        // line, how far along it, side (+1 right, -1 left)
        private static readonly (int line, float at, int side)[] Villages =
        {
            (0, 0.72f, -1), (1, 0.28f, 1), (1, 0.72f, -1), (2, 0.5f, -1), (3, 0.74f, 1),
            (4, 0.7f, 1), (5, 0.5f, -1), (6, 0.74f, 1), (7, 0.5f, 1)
        };

        // ---------- Models ----------

        private static Models BuildModels()
        {
            Directory.CreateDirectory(Root + "Prefabs/Scenery");
            return new Models
            {
                Houses = new[] { Model("House_Small"), Model("House_Long"), Model("House_Tall"), Model("House_Shop") },
                Pines = Make(3, i => Model("Pine_" + i)),
                LeafTrees = Make(3, i => Model("Tree_" + i)),
                Boulders = Make(3, i => Model("Boulder_" + i)),
                Bush = Model("Bush"), Grass = Model("Grass", false), Pole = Model("TelegraphPole"),
                Cabin = Model("Cabin"), Barn = Model("Barn"), Well = Model("Well"), Silo = Model("Silo"),
                Station = Model("StationHouse"),
                Factory = Model("Ironworks", true, t =>
                {
                    Smoke(t, new Vector3(9.3f, 16.2f, 5), 2.5f, 1.2f, 4.2f);
                    Smoke(t, new Vector3(9.3f, 13.2f, -3), 2.5f, 1.2f, 3.6f);
                }),
                SaltPile = Model("SaltPile"), WaterTower = Model("WaterTower"),
                Windmill = Model("Windmill", true, t =>
                {
                    GameObject blades = Part(t, "Blades", "WindmillBlades");
                    blades.transform.localPosition = new Vector3(0, 6.1f, -3);
                    blades.AddComponent<Spinner>();
                }),
                Pier = Model("Pier"), Boat = Model("Boat"), Lamp = Model("Lamp"), Sheep = Model("Sheep"), Fence = Model("Fence"), Bridge = Model("Bridge")
            };
        }

        private static GameObject[] Make(int count, Func<int, GameObject> make)
        {
            var all = new GameObject[count];
            for (int i = 0; i < count; i++) all[i] = make(i);
            return all;
        }

        private static GameObject Model(string name, bool outline = true, Action<Transform> edit = null)
        {
            GameObject go = Part(null, name, name);
            if (!outline) go.GetComponent<MeshRenderer>().sharedMaterial = NoLine;
            edit?.Invoke(go.transform);
            return SavePrefab(go, "Scenery/" + name);
        }

        /// <summary>The same model wears other colours in each region: roofs, leaves, rocks.</summary>
        private static Material Dress(string model, int region)
        {
            var look = Regions[region];
            string city = Stations[region].name;
            if (model.StartsWith("Tree") || model == "Bush") return Toon("Leaf_" + city, Hex(look.leaf));
            if (model.StartsWith("Pine")) return Toon("Pine_" + city, Hex(look.pine));
            if (model.StartsWith("Boulder") || model == "MineHill") return Toon("Rock_" + city, Hex(look.rock));
            if (model == "Grass") return Toon("Grass_" + city, Color.Lerp(Hex(look.ground), Hex(look.pine), 0.3f), false, true);
            return model.StartsWith("Field") ? NoLine : Toon("Roof_" + city, Hex(look.roof));
        }

        // ---------- Placing ----------

        private static void BuildScenery(Placer place, LineView[] lines, Models m)
        {
            var r = new System.Random(7);
            BuildTelegraphLine(place, lines, m);
            for (int s = 0; s < Stations.Length; s++) BuildCity(place, s, m, r);
            foreach (var (line, at, side) in Villages) BuildVillage(place, lines[line].Path, at, side, m, r);
            BuildCoast(place, lines, m);

            // Plants stand near the lines, because the camera never leaves the train.
            place.StartGroup("Nature");
            for (int i = 0; i < 3600; i++)
            {
                RailPath path = lines[r.Next(lines.Length)].Path;
                path.Sample((float)r.NextDouble() * path.Length, false, out Vector3 p, out Vector3 forward);
                float away = Mathf.Lerp(9, 62, (float)r.NextDouble()) * (r.Next(2) * 2 - 1);
                Plant(place, p + Vector3.Cross(Vector3.up, forward) * away, m, r);
            }
        }

        private static void Plant(Placer place, Vector3 p, Models m, System.Random r)
        {
            var land = Land[NearestStation(p)];
            // Noise leaves clearings and thickets. Even spacing would look planted.
            float thick = Mathf.PerlinNoise(p.x * 0.035f + 50, p.z * 0.035f + 50);
            double pick = r.NextDouble();
            float scale = 0.8f + (float)r.NextDouble() * 0.7f;
            if (pick < land.pine + land.leaf)
            {
                if (thick < 0.42f) return;
                GameObject[] trees = pick < land.pine ? m.Pines : m.LeafTrees;
                place.Try(trees[r.Next(trees.Length)], p, r.Next(360), 1.3f, 5f * scale, scale);
            }
            else if (pick < land.pine + land.leaf + land.rock)
            {
                if (thick > 0.6f) return;
                if (land.rock > 0.5f) scale *= 1.5f;
                place.Try(m.Boulders[r.Next(m.Boulders.Length)], p, r.Next(360), 2f * scale, 2.2f * scale, scale);
            }
            else if (r.Next(2) == 0) place.Try(m.Bush, p, r.Next(360), 0.8f, 0.8f, scale, 4f);
            else place.Try(m.Grass, p, r.Next(360), 0.4f, 0.4f, scale * 1.2f, 2.8f);
        }

        /// <summary>The wire that brings the telegraph messages runs beside every line.</summary>
        private static void BuildTelegraphLine(Placer place, LineView[] lines, Models m)
        {
            place.StartGroup("Telegraph");
            for (int i = 0; i < lines.Length; i++)
                for (float d = 64; d < lines[i].Path.Length - 64; d += 26)
                {
                    LineView line = lines[i];
                    if (Array.Exists(Sites, site => site.line == i && Mathf.Abs(site.at * line.Path.Length - d) < 17)) continue; // the dock is there
                    line.Path.Sample(d, false, out Vector3 p, out Vector3 forward);
                    Vector3 outward = Vector3.Cross(Vector3.up, forward);
                    if (Vector3.Dot(outward, new Vector3(1, 0, 1)) < 0) outward = -outward;
                    place.Try(m.Pole, p + outward * 4.6f, Quaternion.LookRotation(forward).eulerAngles.y, 0.4f, 0, 1, 3.6f);
                }
        }

        /// <summary>Piers and boats on the sea beside the line.</summary>
        private static void BuildCoast(Placer place, LineView[] lines, Models m)
        {
            place.StartGroup("Coast");
            foreach (var (line, from, to, side) in Coasts)
                for (int i = 0; i < 4; i++)
                {
                    RailPath path = lines[line].Path;
                    path.Sample(path.Length * Mathf.Lerp(from + 0.1f, to - 0.1f, i / 3f), false, out Vector3 p, out Vector3 forward);
                    Vector3 sea = Vector3.Cross(Vector3.up, forward) * side;
                    float yaw = Quaternion.LookRotation(forward).eulerAngles.y;
                    if (i == 1) place.Force(m.Pier, p + sea * 31, yaw + 90, 6, 1, 0);
                    place.Force(m.Boat, p + sea * (i == 1 ? 38 : 33 + i * 3) + forward * 5, yaw + i * 35 - 20, 4, 1, WaterLevel);
                }
        }

        private static void BuildCity(Placer place, int station, Models m, System.Random r)
        {
            place.StartGroup(Stations[station].name);
            Vector3 centre = Position(station), along = Heading(station), across = Vector3.Cross(Vector3.up, along);
            float yaw = Headings[station];
            // Behind the train as the camera sees it, so the station house never hides the platform
            float far = Vector3.Dot(across, new Vector3(1, 0, 1)) > 0 ? 1 : -1;

            place.Try(m.Station, centre + across * far * 13, far > 0 ? yaw : yaw + 180, 7, 0, 1, 2f);

            foreach (float side in new[] { -11f, 11f }) place.Try(m.Lamp, centre + across * far * 8 + along * side, 0, 0.4f, 0, 1, 3);

            Vector3 edge = centre + across * far * 34;
            switch (Stations[station].name)
            {
                case "Ironford":
                    place.Near(m.Factory, edge, yaw, 12, 8, r);
                    break;
                case "Saltwick":
                    place.Patch("SaltFlat", Hex("fdf1da"), centre + across * far * 60, 36, r);
                    for (int i = 0; i < 7; i++) place.Near(m.SaltPile, edge + along * (i * 16 - 48), r.Next(360), 6, 4, r);
                    break;
                case "Whitebrook":
                    // Ada's mill. Its own dice, so the town around it stays as it was.
                    place.Near(m.Windmill, centre + across * far * 24 - along * 20, 45, 6, 11, new System.Random(6));
                    for (int i = 0; i < 2; i++) place.Near(m.Silo, edge + along * (i * 6), yaw, 2.5f, 8, r);
                    break;
                case "Stonewell":
                    for (int i = 0; i < 3; i++) place.Near(m.WaterTower, edge + along * (i * 14 - 14), yaw, 3.5f, 10, r);
                    break;
                case "Windcliff":
                    for (int i = 0; i < 4; i++) place.Near(m.Windmill, edge + along * (i * 22 - 33), 45, 6, 11, r);
                    break;
                case "Skyhaven":
                    place.Force(m.Pier, centre + across * far * 50, yaw + 90 * far, 5, 1, 0);
                    place.Force(m.Boat, centre + across * far * 60 + along * 9, yaw + 30, 4, 1, WaterLevel);
                    break;
            }

            for (int row = -5; row <= 4; row += 2)
                place.Street(centre + across * (row * 11 + 5.5f), yaw, 118 - Mathf.Abs(row) * 10);

            // Houses stand along the streets, with a gap here and there
            for (int row = -5; row <= 5; row++)
                for (int column = -5; column <= 5; column++)
                {
                    if (r.NextDouble() < 0.3 + 0.05 * Mathf.Abs(column)) continue;
                    Vector3 p = centre + along * (column * 12 + r.Next(-1, 2)) + across * (row * 11 + r.Next(-1, 2));
                    GameObject house = station == 2 && r.Next(3) == 0 ? m.Cabin : m.Houses[r.Next(m.Houses.Length)];
                    place.Try(house, p, yaw + r.Next(2) * 90 + r.Next(-4, 5), 5, 7, 1);
                }
        }

        private static void BuildVillage(Placer place, RailPath path, float at, int side, Models m, System.Random r)
        {
            place.StartGroup("Village");
            path.Sample(path.Length * at, false, out Vector3 p, out Vector3 forward);
            Vector3 centre = p + Vector3.Cross(Vector3.up, forward) * side * 33;
            float yaw = Quaternion.LookRotation(forward).eulerAngles.y;
            Quaternion turn = Quaternion.Euler(0, yaw, 0);

            place.Near(m.Well, centre, yaw, 2, 3, r);
            place.Near(m.Barn, centre + turn * new Vector3(0, 0, 17), yaw + 90, 6, 7, r);
            for (int i = 0; i < 9; i++)
            {
                Vector3 out1 = Quaternion.Euler(0, i * 40 + r.Next(-8, 9), 0) * Vector3.forward;
                GameObject house = r.Next(3) == 0 ? m.Cabin : m.Houses[r.Next(2)];
                place.Try(house, centre + out1 * (10 + r.Next(7)), yaw + r.Next(4) * 90 + r.Next(-12, 13), 4.2f, 5.5f, 1);
            }
            for (int i = 0; i < 8; i++) // a flock between the houses and the fields
                place.Try(m.Sheep, centre + turn * new Vector3(side * -8 + r.Next(-60, 61) / 10f, 0, -13 + r.Next(-40, 41) / 10f), r.Next(360), 0.8f, 1.2f, 1, 4);
            for (int i = 0; i < 4; i++)
                place.Field(m, centre + turn * new Vector3(side * (i / 2 * 13 - 2), 0, -24 - i % 2 * 15), yaw, i % 2 == 0);
        }

        private static int NearestStation(Vector3 p)
        {
            int best = 0;
            for (int i = 1; i < Stations.Length; i++)
                if ((Position(i) - p).sqrMagnitude < (Position(best) - p).sqrMagnitude) best = i;
            return best;
        }

        /// <summary>A flat shape on the ground. It is white: the material brings the colour.</summary>
        private static GameObject FlatModel(string name, Vector3[] corners, int[] triangles)
        {
            string path = Root + "Art/World/" + name + ".asset";
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (mesh == null)
            {
                mesh = new Mesh { name = name };
                AssetDatabase.CreateAsset(mesh, path);
            }
            mesh.Clear();
            mesh.vertices = corners;
            mesh.normals = Array.ConvertAll(corners, _ => Vector3.up);
            mesh.colors = Array.ConvertAll(corners, _ => Color.white);
            mesh.uv = Array.ConvertAll(corners, _ => new Vector2(2, 0)); // 2: takes the tint
            mesh.triangles = triangles;
            mesh.RecalculateBounds();
            EditorUtility.SetDirty(mesh);
            var go = new GameObject(name);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return SavePrefab(go, "Scenery/" + name);
        }

        private static Transform Group(Transform parent, string name)
        {
            Transform group = new GameObject(name).transform;
            group.SetParent(parent, false);
            return group;
        }

        /// <summary>Puts models down only where they block neither the train, the camera nor each other.</summary>
        private sealed class Placer
        {
            private const float CameraSlope = 1.43f; // 1 / tan(35 degrees): ground hidden per metre of height

            private static readonly Vector3 AwayFromCamera = new Vector3(0.7071f, 0, 0.7071f);

            private readonly List<Vector3> _track = new List<Vector3>();
            private readonly List<(Vector3 at, float radius)> _taken = new List<(Vector3, float)>();
            private readonly Transform _root;
            private readonly Country _country;
            private readonly GameObject[] _fields = { Model("Field_Crop", false), Model("Field_Soil", false) };
            private Transform _group;

            public Placer(LineView[] lines, Transform root, Country country)
            {
                _root = root;
                _country = country;
                foreach (LineView line in lines)
                    for (float d = -LineView.YardLength; d < line.Path.Length + LineView.YardLength; d += 3f)
                    {
                        line.Path.Sample(d, false, out Vector3 p, out _);
                        _track.Add(p);
                    }
            }

            public void StartGroup(string name) => _group = Group(_root, name);
            public void UseGroup(Transform group) => _group = group;

            public void Street(Vector3 p, float yaw, float length)
            {
                for (float z = -0.5f; z <= 0.5f; z += 0.125f) // no street through the lake
                    if (_country.Height(p + Quaternion.Euler(0, yaw, 0) * new Vector3(0, 0, z * length)) < -0.2f) return;
                var corners = new[] { new Vector3(-1.7f, 0, -59), new Vector3(-1.7f, 0, 59), new Vector3(1.7f, 0, 59), new Vector3(1.7f, 0, -59) };
                var go = (GameObject)PrefabUtility.InstantiatePrefab(FlatModel("Street", corners, new[] { 0, 1, 2, 0, 2, 3 }), _group);
                go.transform.SetPositionAndRotation(p + Vector3.up * 0.012f, Quaternion.Euler(0, yaw, 0));
                go.transform.localScale = new Vector3(1, 1, length / 118f);
                int region = NearestStation(p);
                go.GetComponent<MeshRenderer>().sharedMaterial =
                    Toon("Street_" + Stations[region].name, Color.Lerp(Hex(Regions[region].ground), Hex("7a4030"), 0.22f), false);
            }

            public bool Try(GameObject prefab, Vector3 p, float yaw, float radius, float height, float scale, float trackGap = 6f)
            {
                foreach (var (at, taken) in _taken)
                    if ((at - p).sqrMagnitude < (taken + radius) * (taken + radius)) return false;

                // The strip of ground this model hides from the camera has to miss the track too.
                Vector3 hidden = AwayFromCamera * height * CameraSlope;
                float gap = radius + trackGap;
                foreach (Vector3 t in _track)
                {
                    float k = height <= 0 ? 0 : Mathf.Clamp01(Vector3.Dot(t - p, hidden) / hidden.sqrMagnitude);
                    if ((p + hidden * k - t).sqrMagnitude < gap * gap) return false;
                }
                float low = _country.Height(p), high = low;
                for (int i = 0; i < 4; i++)
                {
                    float h = _country.Height(p + Quaternion.Euler(0, i * 90, 0) * Vector3.forward * Mathf.Max(radius * 0.7f, 1.2f));
                    (low, high) = (Mathf.Min(low, h), Mathf.Max(high, h));
                }
                if (low < -0.2f || high - low > 1.6f) return false; // in the water, or on a slope
                Force(prefab, p, yaw, radius, scale, low);
                return true;
            }

            /// <summary>Looks for a free spot around <paramref name="p"/>, a little further out each time.</summary>
            public void Near(GameObject prefab, Vector3 p, float yaw, float radius, float height, System.Random r)
            {
                for (int i = 0; i < 60; i++)
                {
                    Vector3 step = Quaternion.Euler(0, r.Next(360), 0) * Vector3.forward * i * 0.6f;
                    if (Try(prefab, p + step, yaw, radius, height, 1)) return;
                }
                Debug.LogWarning("No room for " + prefab.name + " near " + p);
            }

            public GameObject Force(GameObject prefab, Vector3 p, float yaw, float radius, float scale = 1, float? height = null)
            {
                var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, _group);
                p.y = height ?? _country.Height(p);
                go.transform.SetPositionAndRotation(p, Quaternion.Euler(0, yaw, 0));
                go.GetComponent<MeshRenderer>().sharedMaterial = Dress(prefab.name, NearestStation(p));
                if (scale != 1) go.transform.localScale = Vector3.one * scale;
                if (radius > 0) _taken.Add((p, radius));
                return go;
            }

            /// <summary>A flat, uneven stain on the ground. The track is drawn above it.</summary>
            public void Patch(string name, Color color, Vector3 centre, float radius, System.Random r)
            {
                const int sides = 22;
                var rim = new Vector3[sides];
                for (int i = 0; i < sides; i++)
                    rim[i] = Quaternion.Euler(0, i * 360f / sides, 0) * Vector3.forward * radius * (0.82f + 0.18f * (float)r.NextDouble());
                var corners = new Vector3[sides + 1];
                var triangles = new int[sides * 3];
                for (int i = 0; i < sides; i++)
                {
                    corners[i] = rim[i];
                    (triangles[i * 3], triangles[i * 3 + 1], triangles[i * 3 + 2]) = (sides, i, (i + 1) % sides);
                }
                var go = (GameObject)PrefabUtility.InstantiatePrefab(FlatModel(name, corners, triangles), _group);
                go.transform.position = centre + Vector3.up * 0.02f;
                go.GetComponent<MeshRenderer>().sharedMaterial = Toon(name, color, false);
            }

            public void Field(Models m, Vector3 centre, float yaw, bool crop)
            {
                foreach (var (at, taken) in _taken)
                    if ((at - centre).sqrMagnitude < (taken + 6) * (taken + 6)) return;
                foreach (Vector3 t in _track)
                    if ((t - centre).sqrMagnitude < 14 * 14) return;
                for (int i = 0; i < 8; i++) // only on level ground, or the hill would cover the crop
                    if (Mathf.Abs(_country.Height(centre + Quaternion.Euler(0, i * 45, 0) * Vector3.forward * 8)) > 0.15f) return;
                Force(_fields[crop ? 0 : 1], centre, yaw, 8);
                Quaternion turn = Quaternion.Euler(0, yaw, 0);
                for (int i = 0; i < 6; i++)
                    foreach (float side in new[] { -6.4f, 6.4f })
                        Force(m.Fence, centre + turn * new Vector3(side, 0, i * 2.1f - 5.3f), yaw, 0);
            }
        }
    }
}
