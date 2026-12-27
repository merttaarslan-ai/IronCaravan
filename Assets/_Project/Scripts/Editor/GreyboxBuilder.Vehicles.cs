using System;
using System.Collections.Generic;
using System.IO;
using IronCaravan.Runtime;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace IronCaravan.Editor
{
    /// <summary>Takes the Blender models into the game: meshes, materials, and the prefabs of everything that moves.</summary>
    public static partial class GreyboxBuilder
    {
        private static List<Mesh> _meshes;

        /// <summary>A model from Blender/ic_models.py by its name there. Forward is +Z, the ground is at Y 0.</summary>
        private static Mesh Shape(string name)
        {
            if (_meshes == null)
            {
                _meshes = new List<Mesh>();
                foreach (string file in Directory.GetFiles(ToonModelImporter.Folder, "*.fbx"))
                    foreach (UnityEngine.Object asset in AssetDatabase.LoadAllAssetsAtPath(file.Replace('\\', '/')))
                        if (asset is Mesh mesh) _meshes.Add(mesh);
            }
            foreach (Mesh mesh in _meshes)
                if (mesh.name == name) return mesh;
            throw new ArgumentException("Blender made no model called " + name);
        }

        // ---------- Materials ----------

        private static Material Toon(string name, Color tint, bool outline = true, bool open = false)
        {
            string path = Root + "Art/Toon/" + name + ".mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(Shader.Find("Iron Caravan/Toon"));
                AssetDatabase.CreateAsset(material, path);
            }
            material.SetColor("_Tint", tint);
            material.SetShaderPassEnabled("SRPDefaultUnlit", outline);
            material.SetFloat("_Cull", (float)(open ? CullMode.Off : CullMode.Back)); // grass is open on one side
            EditorUtility.SetDirty(material);
            return material;
        }

        private static Material Plain => Toon("Toon", Color.white);
        private static Material NoLine => Toon("ToonNoLine", Color.white, false);
        private static Material CrateOf(Color good) => Toon("Good_" + ColorUtility.ToHtmlStringRGB(good), good);

        // ---------- Prefabs ----------

        private static GameObject[] BuildWagons()
        {
            _meshes = null;
            var root = new GameObject("Wagon_Base");
            Part(root.transform, "Body", "Wagon_Plain");
            GameObject basePrefab = SavePrefab(root, "Wagons/Wagon_Base");

            GameObject cargo = Variant(basePrefab, "Wagons/Wagon_Cargo", "Wagon_Cargo", w =>
            {
                var crates = new MeshRenderer[16];
                for (int i = 0; i < crates.Length; i++)
                {
                    // A full layer of eight, then four on top, then the corners beside those four
                    float x = i % 2 == 0 ? -0.46f : 0.46f;
                    float z = i < 8 ? i / 2 * 0.98f - 1.47f : i < 12 ? (i - 8) / 2 * 0.98f - 0.49f : (i - 12) / 2 * 2.94f - 1.47f;
                    crates[i] = Crate(w, new Vector3(x, i < 8 ? 1.31f : 2.16f, z));
                }
                Set(w.gameObject.AddComponent<WagonCargoView>(), ("crates", crates));
                Upgrades(w, new[] { "Up_Cargo2" }, new string[0], new[] { "Up_Cargo3" });
                WagonWheels(w);
            });
            GameObject armored = Variant(basePrefab, "Wagons/Wagon_Armored", "Wagon_Armored", w =>
            {
                WagonWheels(w);
                Upgrades(w, new[] { "Up_Armored2" }, new string[0], new[] { "Up_Armored3" });
            });
            GameObject passenger = Variant(basePrefab, "Wagons/Wagon_Passenger", "Wagon_Passenger", w =>
            {
                WagonWheels(w);
                Upgrades(w, new[] { "Up_Passenger2" }, new[] { "Up_Luggage" }, new[] { "Up_Passenger3" });
            });
            GameObject locomotive = Variant(basePrefab, "Locomotive", "Locomotive", w =>
            {
                Smoke(w, new Vector3(0, 4.05f, 1.78f), 7f, 0.42f, 1.7f);
                var rods = new Transform[2];
                for (int i = 0; i < 2; i++)
                {
                    rods[i] = Part(w, "Rod", "Side_Rod").transform;
                    rods[i].localPosition = new Vector3(i == 0 ? -0.9f : 0.9f, 0.82f, -0.6f); // the height of the driving axles
                }
                Set(w.gameObject.AddComponent<WheelsView>(), ("rods", rods), ("axles", new[]
                {
                    Axle(w, "Axle_Drive", 0.62f, -1.25f), Axle(w, "Axle_Drive", 0.62f, 0.05f),
                    Axle(w, "Axle_Front", 0.36f, 1.15f), Axle(w, "Axle_Front", 0.36f, 1.85f)
                }));
                Upgrades(w, new[] { "Up_Loco2" }, new string[0], new[] { "Up_Loco3", "Up_Clock" });
            });
            return new[] { locomotive, cargo, armored, passenger };
        }

        private static void Upgrades(Transform wagon, string[] second, string[] onlySecond, string[] third)
        {
            GameObject Add(string shape)
            {
                GameObject part = Part(wagon, shape, shape);
                part.SetActive(false);
                return part;
            }
            Set(wagon.gameObject.AddComponent<WagonUpgradeView>(), ("second", Array.ConvertAll(second, Add)),
                ("onlySecond", Array.ConvertAll(onlySecond, Add)), ("third", Array.ConvertAll(third, Add)));
        }

        private static void WagonWheels(Transform wagon) => Set(wagon.gameObject.AddComponent<WheelsView>(), ("rods", new Transform[0]),
            ("axles", System.Array.ConvertAll(new[] { -1.87f, -1.03f, 1.03f, 1.87f }, z => Axle(wagon, "Axle_Wagon", 0.34f, z))));

        private static Transform Axle(Transform wagon, string shape, float radius, float z)
        {
            Transform axle = Part(wagon, shape, shape).transform;
            axle.localPosition = new Vector3(0, WheelsView.RailTop + radius, z);
            return axle;
        }

        /// <summary>Saved from an instance of the base, so it becomes a Prefab Variant.</summary>
        private static GameObject Variant(GameObject basePrefab, string path, string shape, Action<Transform> edit)
        {
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(basePrefab);
            instance.transform.Find("Body").GetComponent<MeshFilter>().sharedMesh = Shape(shape);
            edit?.Invoke(instance.transform);
            return SavePrefab(instance, path);
        }

        private static GameObject Part(Transform parent, string name, string shape)
        {
            var go = new GameObject(name);
            if (parent != null) go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = Shape(shape);
            go.AddComponent<MeshRenderer>().sharedMaterial = Plain;
            return go;
        }

        private static MeshRenderer Crate(Transform parent, Vector3 position)
        {
            GameObject go = Part(parent, "Crate", "Crate");
            go.transform.localPosition = position;
            return go.GetComponent<MeshRenderer>();
        }

        private static LineRenderer Tracer(Transform parent)
        {
            var tracer = new GameObject("Tracer").AddComponent<LineRenderer>();
            tracer.transform.SetParent(parent, false);
            tracer.widthMultiplier = 0.15f;
            tracer.sharedMaterial = Paint(Hex("d93a2f"));
            tracer.shadowCastingMode = ShadowCastingMode.Off;
            return tracer;
        }

        /// <summary>Low-poly puffs that stay behind in the world while the chimney moves on.</summary>
        private static void Smoke(Transform parent, Vector3 chimney, float perSecond, float from, float to)
        {
            var go = new GameObject("Smoke");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = chimney;
            go.transform.localRotation = Quaternion.Euler(-90, 0, 0);
            var particles = go.AddComponent<ParticleSystem>();
            ParticleSystem.MainModule main = particles.main;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startLifetime = new ParticleSystem.MinMaxCurve(1.5f, 2.1f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(1.2f, 1.8f);
            main.startSize = 1f;
            main.startRotation3D = true;
            main.startRotationY = new ParticleSystem.MinMaxCurve(0, Mathf.PI * 2);
            main.maxParticles = 40;
            ParticleSystem.EmissionModule emission = particles.emission;
            emission.rateOverTime = perSecond;
            ParticleSystem.ShapeModule shape = particles.shape;
            shape.angle = 6;
            shape.radius = 0.05f;
            ParticleSystem.SizeOverLifetimeModule size = particles.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1, new AnimationCurve(new Keyframe(0, from), new Keyframe(0.75f, to), new Keyframe(1, 0)));
            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = ParticleSystemRenderMode.Mesh;
            renderer.mesh = Shape("Puff");
            renderer.sharedMaterial = NoLine;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
        }
    }
}
