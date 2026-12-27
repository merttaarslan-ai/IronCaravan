using System.IO;
using IronCaravan.Runtime;
using IronCaravan.Simulation;
using Unity.Mathematics;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.Splines;
using UnityEngine.UIElements;

namespace IronCaravan.Editor
{
    /// <summary>
    /// Builds the greybox data, prefabs and World scene in one go.
    /// Running it again OVERWRITES them: after you edit the scene by hand, do not use it.
    /// </summary>
    public static partial class GreyboxBuilder
    {
        private const string Root = "Assets/_Project/";
        private const int BanditLayer = 6;
        private const int GroundLayer = 7;

        private static readonly (string name, int x, int z)[] Stations =
        {
            ("Ironford", 0, 0), ("Saltwick", 270, -60), ("Whitebrook", 150, 260),
            ("Stonewell", -230, 190), ("Windcliff", -190, -210), ("Skyhaven", 430, 330)
        };

        // What each city pays extra for, in the order of Stations
        private static readonly string[] CityWants = { "Iron ore", "Timber", "Coal", "Copper", "Honey", "Salt" };

        private static readonly (string name, string line)[] Keepers =
        {
            ("Martha", "My furnace is hungry."), ("Silas", "The sea took our pier."), ("Ada", "Nights are cold up here."),
            ("Gideon", "The quake cracked our bells."), ("Wren", "The wind took our bees."), ("Aras", "Nothing stays fresh for long.")
        };

        // A property, not a field: the colours live in other files and may not be set yet when fields are
        private static (string name, int price, int weight, int rarity, Color crate)[] GoodsTable => new[]
        {
            ("Salt", 8, 2, 1, Hex("ffffff")), ("Coal", 10, 4, 1, Hex("3a3648")), ("Wheat", 12, 3, 1, Hex("ffdf6b")), ("Timber", 16, 2, 1, Hex("b8693c")),
            ("Iron ore", 20, 3, 1, Hex("8d94a8")), ("Tea", 24, 1, 2, Hex("5da548")), ("Copper", 30, 5, 2, Hex("e07b3f")),
            ("Honey", 40, 1, 3, Hex("f5a81c")), ("Carpets", 55, 4, 3, Hex("d93a2f")), ("Silk", 90, 2, 4, Hex("9a5fb5")),
            ("Saffron", 160, 1, 5, Hex("ff5f2e"))
        };

        // Compass heading of the main track through each station, in degrees
        private static readonly float[] Headings = { 80, 10, 95, 0, 5, 70 };

        // from, to, leaves the first station ahead (+1) or behind (-1), same for the second,
        // canyon, then the points the line bends through (x, z)
        private static readonly (int a, int b, int sideA, int sideB, bool canyon, float[] via)[] Lines =
        {
            (0, 1, 1, -1, false, new float[] { 103, -27, 209, -135 }),
            (0, 2, 1, -1, false, new float[] { 86, 58, 69, 119, 51, 227 }),
            (1, 2, 1, 1, false, new float[] { 290, 65, 270, 127, 269, 206 }),
            (0, 3, -1, -1, false, new float[] { -109, 21, -187, 84 }),
            (2, 3, -1, 1, false, new float[] { 31, 297, -55, 268, -176, 298 }),
            (0, 4, -1, -1, false, new float[] { -98, -72, -51, -174, -156, -291 }),
            (3, 4, -1, 1, false, new float[] { -255, 71, -228, -23, -216, -95 }),
            (2, 5, 1, -1, true, new float[] { 260, 275, 325, 270 })
        };

        [MenuItem("Iron Caravan/Rebuild greybox (overwrites scene)")]
        public static void BuildFromMenu()
        {
            if (EditorUtility.DisplayDialog("Rebuild greybox",
                    "This replaces the World scene, prefabs and data assets.", "Replace", "Cancel")) Build();
        }

        /// <summary>Wagon prefabs and their data only. The scene does not know them, so it stays as it is.</summary>
        [MenuItem("Iron Caravan/Rebuild wagons")]
        public static void RebuildWagons()
        {
            AssetDatabase.Refresh();
            BuildWagonData(BuildWagons());
            AssetDatabase.SaveAssets();
        }

        public static void Build()
        {
            SetLayerName(BanditLayer, "Bandit");
            SetLayerName(GroundLayer, "Ground");
            foreach (string folder in new[] { "Art/Toon", "Art/World", "Data", "Prefabs/Wagons" })
                Directory.CreateDirectory(Root + folder);
            AssetDatabase.Refresh();

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            GameDefinition game = BuildData(BuildWagons());
            BuildWorld(game);
            EditorSceneManager.SaveScene(scene, Root + "Scenes/World.unity");
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(Root + "Scenes/World.unity", true) };
            AssetDatabase.SaveAssets();
        }

        // ---------- Prefabs ----------

        private static GameObject SavePrefab(GameObject source, string path)
        {
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(source, Root + "Prefabs/" + path + ".prefab");
            Object.DestroyImmediate(source);
            return prefab;
        }

        // ---------- Data ----------

        private static GameDefinition BuildData(GameObject[] prefabs)
        {
            Object[] wagons = BuildWagonData(prefabs);

            Object[] goods = System.Array.ConvertAll(GoodsTable, g => (Object)Asset<GoodDefinition>(GoodFile(g.name),
                ("displayName", g.name), ("basePrice", g.price), ("weight", g.weight), ("rarity", g.rarity),
                ("crateMaterial", CrateOf(g.crate))));

            var stations = new Object[Stations.Length];
            for (int i = 0; i < stations.Length; i++)
                stations[i] = Asset<StationDefinition>("Station_" + Stations[i].name,
                    ("displayName", Stations[i].name),
                    ("mapPosition", new Vector2(Stations[i].x, Stations[i].z)), ("wanted", GoodNamed(CityWants[i])),
                    ("keeperName", Keepers[i].name), ("keeperLine", Keepers[i].line), ("keeperFace", Picture("Face_" + Keepers[i].name)));

            Object[] waves =
            {
                Asset<BanditWaveDefinition>("Wave_Scouts", ("lineProgress", 0.25f), ("riders", 1), ("minConnectedCities", 1)),
                Asset<BanditWaveDefinition>("Wave_Raiders", ("lineProgress", 0.45f), ("riders", 3), ("minConnectedCities", 3)),
                Asset<BanditWaveDefinition>("Wave_Gang", ("lineProgress", 0.65f), ("riders", 5), ("minConnectedCities", 5))
            };

            return Asset<GameDefinition>("Game",
                ("locomotive", wagons[0]), ("cargo", wagons[1]), ("armored", wagons[2]), ("passenger", wagons[3]),
                ("goods", goods), ("stations", stations), ("waves", waves),
                ("turkish", AssetDatabase.LoadAssetAtPath<TextAsset>(Root + "Data/Turkish.txt")),
                ("canyonRows", new[] { "S.#.....", "..#.##..", ".##.#...", "......#.", "##.#...G" }),
                ("canyonTrackLimit", 11));
        }

        /// <summary>
        /// The first upgrade costs less than a new wagon of the kind, otherwise nobody would buy it.
        /// The prices were tuned by letting bots play the game.
        /// </summary>
        private static Object[] BuildWagonData(GameObject[] prefabs) => new[]
        {
            Wagon("Locomotive", WagonKind.Locomotive, 30, 0, 0, prefabs[0], (200, "SpeedFactor", 1.15f), (300, "RewindSeconds", 15f)),
            Wagon("Cargo wagon", WagonKind.Cargo, 12, 20, 100, prefabs[1], (80, "TwoHolds", true), (120, "Capacity", 30)),
            Wagon("Armored wagon", WagonKind.Armored, 22, 0, 140, prefabs[2], (100, "CutSeconds", 15f), (150, "CutSeconds", 20f)),
            Wagon("Passenger wagon", WagonKind.Passenger, 14, 6, 120, prefabs[3], (80, "Capacity", 8), (250, "VipFare", 2))
        };

        private static Object Wagon(string name, WagonKind kind, float mass, int capacity, int price, GameObject prefab,
            (int price, string field, object value) second, (int price, string field, object value) third) =>
            Asset<WagonDefinition>("Wagon_" + kind, ("displayName", name), ("kind", (int)kind), ("mass", mass),
                ("capacity", capacity), ("price", price), ("prefab", prefab),
                ("upgrades", new[] { Upgrade(second), Upgrade(third) }),
                ("pictures", new[] { Picture("Wagon_" + kind + "_1"), Picture("Wagon_" + kind + "_2"), Picture("Wagon_" + kind + "_3") }));

        private static (string field, object value)[] Upgrade((int price, string field, object value) u) =>
            new[] { ("Price", (object)u.price), (u.field, u.value) };

        private static string GoodFile(string name) => "Good_" + name.Replace(" ", "");

        private static Object GoodNamed(string name) =>
            AssetDatabase.LoadAssetAtPath<GoodDefinition>(Root + "Data/" + GoodFile(name) + ".asset");

        private static T Asset<T>(string name, params (string field, object value)[] values) where T : ScriptableObject
        {
            string path = Root + "Data/" + name + ".asset";
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset == null)
            {
                asset = ScriptableObject.CreateInstance<T>();
                AssetDatabase.CreateAsset(asset, path);
            }
            Set(asset, values);
            return asset;
        }

        // ---------- Scene ----------

        private static void BuildWorld(GameDefinition game)
        {
            // The shaders bring their own shade colour. Fog is only a breath of air, until a salt storm thickens it.
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = Color.black;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = Hex("fff0d0");
            RenderSettings.fogStartDistance = 60f;
            RenderSettings.fogEndDistance = 900f;

            var sun = new GameObject("Sun").AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.shadows = LightShadows.Soft;
            sun.shadowBias = 0.4f;
            sun.shadowNormalBias = 0.4f;
            sun.transform.rotation = Quaternion.Euler(48, 98, 0);

            var world = new GameObject("World").transform;
            var lines = new LineView[Lines.Length];
            for (int i = 0; i < Lines.Length; i++) lines[i] = BuildLine(world, i);
            var director = new GameObject("GameDirector").AddComponent<GameDirector>();
            Models models = BuildModels();
            var country = new Country(lines);
            country.Build(world);
            Transform bridges = Group(world, "Bridges");
            foreach (var (at, forward) in country.Crossings)
            {
                var bridge = (GameObject)PrefabUtility.InstantiatePrefab(models.Bridge, bridges);
                bridge.transform.SetPositionAndRotation(at, Quaternion.LookRotation(forward));
            }
            var place = new Placer(lines, Group(world, "Scenery"), country);
            FreightStopView[] freight = BuildFreightStops(world, lines, place, models, director);
            BuildScenery(place, lines, models);
            var throttle = new InputAction("Throttle", InputActionType.Value);
            throttle.AddCompositeBinding("1DAxis").With("Positive", "<Keyboard>/w").With("Negative", "<Keyboard>/s");
            throttle.AddCompositeBinding("1DAxis").With("Positive", "<Keyboard>/upArrow").With("Negative", "<Keyboard>/downArrow");
            SetAction(director, "throttle", throttle);
            SetAction(director, "brake", Button("Brake", "<Keyboard>/space"));
            SetAction(director, "rewind", Button("Rewind", "<Keyboard>/r"));
            SetAction(director, "loadFirst", Button("Load first", "<Keyboard>/1"));
            SetAction(director, "loadSecond", Button("Load second", "<Keyboard>/2"));
            SetAction(director, "unload", Button("Unload", "<Keyboard>/q"));
            Set(director, ("definition", game), ("lines", lines), ("freightStops", freight));

            var train = new GameObject("Train").AddComponent<TrainFollowView>();
            Set(train, ("director", director));

            var camera = new GameObject("Main Camera") { tag = "MainCamera" }.AddComponent<Camera>();
            camera.gameObject.AddComponent<AudioListener>();
            camera.orthographic = true;
            camera.orthographicSize = 17f;
            camera.farClipPlane = 400f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = RenderSettings.fogColor;
            camera.transform.rotation = Quaternion.Euler(35, 45, 0);
            var rig = camera.gameObject.AddComponent<IsometricCamera>();
            Set(rig, ("director", director), ("train", train));
            SetAction(rig, "zoom", new InputAction("Zoom", InputActionType.Value, "<Mouse>/scroll/y"));

            BuildRaid(director, train, camera);
            BuildPlatform(director);
            Set(new GameObject("Storm").AddComponent<StormView>(), ("director", director));
            BuildUI(director);
        }

        private static LineView BuildLine(Transform world, int index)
        {
            var (a, b, sideA, sideB, canyon, via) = Lines[index];
            float3 outA = Heading(a) * sideA, outB = Heading(b) * sideB;
            const float straight = LineView.YardLength + 5f;

            var go = new GameObject("Line " + Stations[a].name + " - " + Stations[b].name);
            go.transform.SetParent(world);
            var container = go.AddComponent<SplineContainer>();
            var spline = new Spline();
            AddStraight(spline, Position(a), Position(a) + (Vector3)outA * straight, outA);
            for (int i = 0; i < via.Length; i += 2)
                spline.Add(new BezierKnot(new float3(via[i], 0, via[i + 1])), TangentMode.AutoSmooth);
            AddStraight(spline, Position(b) + (Vector3)outB * straight, Position(b), -outB);
            container.Spline = spline;

            var view = go.AddComponent<LineView>();
            // Lines share the main track through a station. Only the first one draws it.
            Set(view, ("stationA", a), ("stationB", b), ("isCanyon", canyon),
                ("drawsStationA", FirstLineAt(a) == index), ("drawsStationB", FirstLineAt(b) == index));
            view.enabled = false;
            view.enabled = true; // draws again, now with the fields above
            go.GetComponent<MeshRenderer>().sharedMaterial = NoLine;
            return view;
        }

        private static void AddStraight(Spline spline, Vector3 from, Vector3 to, float3 direction)
        {
            float3 reach = direction * (Vector3.Distance(from, to) / 3f);
            float3 curve = direction * 24f; // how softly the curve starts or ends
            bool leaving = spline.Count == 0;
            spline.Add(new BezierKnot(from, leaving ? -reach : -curve, reach), TangentMode.Broken);
            spline.Add(new BezierKnot(to, -reach, leaving ? curve : reach), TangentMode.Broken);
        }

        private static int FirstLineAt(int station) =>
            System.Array.FindIndex(Lines, line => line.a == station || line.b == station);

        private static Vector3 Position(int station) => new Vector3(Stations[station].x, 0, Stations[station].z);

        private static Vector3 Heading(int station) => Quaternion.Euler(0, Headings[station], 0) * Vector3.forward;

        private static void BuildRaid(GameDirector director, TrainFollowView train, Camera camera)
        {
            var bandit = new GameObject("Bandit") { layer = BanditLayer };
            Part(bandit.transform, "Rider", "Bandit");
            Transform bar = Box(bandit.transform, "CutBar", new Vector3(0, 3.6f, 0), new Vector3(0, 0.3f, 0.3f), Hex("d93a2f"));
            var hitbox = bandit.AddComponent<SphereCollider>();
            hitbox.center = new Vector3(0, 1.4f, 0);
            hitbox.radius = 2.2f; // generous: the target moves
            Set(bandit.AddComponent<BanditView>(), ("cutBar", bar));
            GameObject prefab = SavePrefab(bandit, "Bandit");

            var raid = new GameObject("BanditRaid").AddComponent<BanditRaidView>();
            LineRenderer tracer = Tracer(raid.transform);
            Set(raid, ("director", director), ("train", train), ("view", camera),
                ("banditPrefab", prefab.GetComponent<BanditView>()), ("tracer", tracer),
                ("banditLayer", (LayerMask)(1 << BanditLayer)));
            SetAction(raid, "fire", Button("Fire", "<Mouse>/leftButton"));
            SetAction(raid, "aim", new InputAction("Aim", InputActionType.Value, "<Mouse>/position"));
        }

        private static void BuildPlatform(GameDirector director)
        {
            GameObject prefab = SavePrefab(Part(null, "Passenger", "Passenger"), "Passenger");

            var platform = new GameObject("Platform").AddComponent<PlatformView>();
            // Beside the first station's track; at runtime the view moves it to the standing train
            platform.transform.SetPositionAndRotation(Heading(0) * -8f + Vector3.Cross(Vector3.up, Heading(0)) * 5f, Quaternion.LookRotation(Heading(0)));
            Transform slab = Part(platform.transform, "Slab", "Platform").transform;
            Set(platform, ("director", director), ("slab", slab),
                ("passengerPrefab", prefab.GetComponent<MeshRenderer>()),
                ("ordinary", Toon("Coat", Hex("2f7f8c"))), ("vip", Toon("CoatVip", Hex("ffcb45"))));
        }

        private static void BuildUI(GameDirector director)
        {
            Picture("Train");
            string path = Root + "UI/PanelSettings.asset";
            var settings = AssetDatabase.LoadAssetAtPath<PanelSettings>(path);
            if (settings == null)
            {
                settings = ScriptableObject.CreateInstance<PanelSettings>();
                AssetDatabase.CreateAsset(settings, path);
            }
            settings.themeStyleSheet = AssetDatabase.LoadAssetAtPath<ThemeStyleSheet>(Root + "UI/Theme.tss");
            settings.scaleMode = PanelScaleMode.ScaleWithScreenSize;
            settings.referenceResolution = new Vector2Int(1920, 1080);
            settings.match = 1f;
            EditorUtility.SetDirty(settings);

            var go = new GameObject("UI");
            go.AddComponent<UIDocument>().panelSettings = settings;
            var ui = go.AddComponent<GameUI>();
            Set(ui, ("director", director), ("styles", AssetDatabase.LoadAssetAtPath<StyleSheet>(Root + "UI/Enamel.uss")));
            SetAction(ui, "back", Button("Back", "<Keyboard>/escape"));
        }

        /// <summary>A picture for the interface: any size, smooth when it is drawn small.</summary>
        private static Texture2D Picture(string name)
        {
            string path = Root + "UI/Pictures/" + name + ".png";
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            if (importer.npotScale != TextureImporterNPOTScale.None || !importer.mipmapEnabled || !importer.alphaIsTransparency)
            {
                importer.npotScale = TextureImporterNPOTScale.None;
                importer.mipmapEnabled = true;
                importer.alphaIsTransparency = true;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        // ---------- Helpers ----------

        private static Material Paint(Color color)
        {
            string path = Root + "Art/Toon/Unlit_" + ColorUtility.ToHtmlStringRGB(color) + ".mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material != null) return material;
            material = new Material(Shader.Find("Universal Render Pipeline/Unlit")) { color = color };
            AssetDatabase.CreateAsset(material, path);
            return material;
        }

        private static Transform Box(Transform parent, string name, Vector3 position, Vector3 scale, Color color) =>
            Primitive(parent, PrimitiveType.Cube, name, position, scale, color);

        private static Transform Primitive(Transform parent, PrimitiveType type, string name,
            Vector3 position, Vector3 scale, Color color)
        {
            GameObject go = GameObject.CreatePrimitive(type);
            go.name = name;
            Object.DestroyImmediate(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            go.transform.localPosition = position;
            go.transform.localScale = scale;
            go.GetComponent<MeshRenderer>().sharedMaterial = Paint(color);
            return go.transform;
        }

        private static InputAction Button(string name, string binding) =>
            new InputAction(name, InputActionType.Button, binding);

        private static void SetAction(Object target, string field, InputAction action)
        {
            var so = new SerializedObject(target);
            so.FindProperty(field).boxedValue = action;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void Set(Object target, params (string field, object value)[] values)
        {
            var so = new SerializedObject(target);
            foreach (var (field, value) in values) Assign(so.FindProperty(field), value, field);
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void Assign(SerializedProperty p, object value, string field)
        {
            if (p == null) throw new System.ArgumentException("No serialized field " + field);
            switch (value)
            {
                case (string field, object value)[] parts: // a struct
                    foreach (var (part, inside) in parts) Assign(p.FindPropertyRelative(part), inside, part);
                    break;
                case System.Array array:
                    p.arraySize = array.Length;
                    for (int i = 0; i < array.Length; i++) Assign(p.GetArrayElementAtIndex(i), array.GetValue(i), field);
                    break;
                case string s: p.stringValue = s; break;
                case int n: p.intValue = n; break;
                case float f: p.floatValue = f; break;
                case bool b: p.boolValue = b; break;
                case LayerMask m: p.intValue = m.value; break;
                case Vector2 v: p.vector2Value = v; break;
                case Object o: p.objectReferenceValue = o; break;
                default: throw new System.ArgumentException("Cannot assign " + field);
            }
        }

        private static void SetLayerName(int layer, string name)
        {
            var tags = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
            tags.FindProperty("layers").GetArrayElementAtIndex(layer).stringValue = name;
            tags.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
