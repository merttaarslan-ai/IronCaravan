using System.Collections.Generic;
using IronCaravan.Runtime;
using UnityEngine;

namespace IronCaravan.Editor
{
    /// <summary>The stops on the open line: forests, mines and a farm, each with a loading dock.</summary>
    public static partial class GreyboxBuilder
    {
        private enum SiteKind { Forest, Mine, Farm }

        // name, kind, line, how far along it, products (the first is common), what it needs
        private static readonly (string name, SiteKind kind, int line, float at, string[] products, string wanted)[] Sites =
        {
            ("Goldfield Farm", SiteKind.Farm, 0, 0.45f, new[] { "Wheat", "Tea" }, "Coal"),
            ("Pinewood Forest", SiteKind.Forest, 1, 0.5f, new[] { "Timber", "Honey" }, "Wheat"),
            ("Blackhill Mine", SiteKind.Mine, 3, 0.5f, new[] { "Iron ore", "Coal" }, "Timber"),
            ("Oakwood Forest", SiteKind.Forest, 4, 0.45f, new[] { "Timber", "Honey" }, "Coal"),
            ("Redrock Mine", SiteKind.Mine, 6, 0.5f, new[] { "Copper", "Iron ore" }, "Wheat")
        };

        private static FreightStopView[] BuildFreightStops(Transform world, LineView[] lines, Placer place, Models m, GameDirector director)
        {
            Transform root = Group(world, "Freight stops");
            GameObject dock = Model("Dock"), sawmill = Model("Sawmill"), logs = Model("LogPile"), stump = Model("Stump"), hay = Model("HayBale"),
                heap = Model("OreHeap"), cart = Model("MineCart"), tower = Model("Headframe"), hill = Model("MineHill");
            var random = new System.Random(21);
            var views = new FreightStopView[Sites.Length];

            for (int i = 0; i < Sites.Length; i++)
            {
                var site = Sites[i];
                RailPath path = lines[site.line].Path;
                path.Sample(path.Length * site.at, false, out Vector3 p, out Vector3 forward);
                Vector3 outward = Vector3.Cross(Vector3.up, forward);
                if (Vector3.Dot(outward, new Vector3(1, 0, 1)) < 0) outward = -outward; // behind the train, as the camera sees it
                Quaternion turn = Quaternion.LookRotation(Vector3.Cross(outward, Vector3.up)); // local X points away from the track
                float yaw = turn.eulerAngles.y;
                Vector3 Spot(float x, float z) => p + turn * new Vector3(x, 0, z);

                var view = new GameObject(site.name).AddComponent<FreightStopView>();
                view.transform.SetParent(root, false);
                view.transform.SetPositionAndRotation(Spot(4.4f, 0), turn);
                place.UseGroup(view.transform);
                place.Force(dock, Spot(4.4f, 0), yaw, 8.5f);

                var crates = new MeshRenderer[16];
                for (int c = 0; c < crates.Length; c++)
                    crates[c] = Crate(view.transform, new Vector3(c / 8 * 1.15f - 1.3f, 1f, c % 8 * 1.0f - 3.6f));
                Set(view, ("director", director), ("definition", FreightAsset(site.name, site.products, site.wanted)),
                    ("line", lines[site.line]), ("at", site.at), ("crates", crates));
                views[i] = view;

                switch (site.kind)
                {
                    case SiteKind.Forest:
                        place.Near(sawmill, Spot(18, 2), yaw, 6, 5, random);
                        place.Near(m.Cabin, Spot(17, -13), yaw + 90, 4, 5, random);
                        for (int k = 0; k < 5; k++) place.Near(logs, Spot(13 + k % 2 * 5, 11 + k * 3), yaw + random.Next(-8, 9), 2.4f, 2, random);
                        for (int k = 0; k < 26; k++) Scatter(place, stump, Spot(0, 0), turn, random, 10, 34, 26, 0.9f, 0.6f);
                        for (int k = 0; k < 420; k++) Scatter(place, m.Pines[random.Next(3)], Spot(0, 0), turn, random, 12, 62, 46, 1.3f, 6);
                        break;
                    case SiteKind.Mine:
                        place.Force(hill, Spot(40, 0), yaw, 22);
                        place.Near(tower, Spot(17, -9), yaw, 4, 9, random);
                        place.Near(m.Cabin, Spot(16, 14), yaw + 90, 4, 5, random);
                        for (int k = 0; k < 3; k++) place.Near(heap, Spot(12 + k * 3, 21 + k * 5), random.Next(360), 3, 2, random);
                        for (int k = 0; k < 3; k++) place.Force(cart, Spot(10.5f + k * 4.2f, 0), yaw + 90, 1.5f);
                        for (int k = 0; k < 90; k++)
                            Scatter(place, m.Boulders[random.Next(3)], Spot(0, 0), turn, random, 12, 60, 45, 2.2f, 3);
                        break;
                    default:
                        place.Near(m.Barn, Spot(18, 0), yaw, 6, 7, random);
                        for (int k = 0; k < 2; k++) place.Near(m.Silo, Spot(19, 9 + k * 5), yaw, 2.3f, 8, random);
                        place.Near(m.Windmill, Spot(21, -15), 45, 6, 11, random);
                        for (int k = 0; k < 14; k++) Scatter(place, hay, Spot(0, 0), turn, random, 10, 26, 26, 1.3f, 1.4f);
                        for (int k = 0; k < 9; k++) place.Field(m, Spot(34 + k / 3 * 13, k % 3 * 16 - 16), yaw, k % 2 == 0);
                        break;
                }
            }
            return views;
        }

        /// <summary>One try at a random spot between <paramref name="near"/> and <paramref name="far"/> metres from the track.</summary>
        private static void Scatter(Placer place, GameObject prefab, Vector3 origin, Quaternion turn, System.Random r,
            float near, float far, int halfLength, float radius, float height)
        {
            Vector3 p = origin + turn * new Vector3(Mathf.Lerp(near, far, (float)r.NextDouble()), 0, r.Next(-halfLength * 10, halfLength * 10) / 10f);
            place.Try(prefab, p, r.Next(360), radius, height, 0.85f + (float)r.NextDouble() * 0.5f);
        }

        private static Object FreightAsset(string name, string[] products, string wanted) =>
            Asset<FreightStopDefinition>("Freight_" + name.Replace(" ", ""), ("displayName", name),
                ("products", System.Array.ConvertAll(products, GoodNamed)), ("wanted", GoodNamed(wanted)),
                ("capacity", 8), ("secondsPerCrate", 3f));
    }
}
