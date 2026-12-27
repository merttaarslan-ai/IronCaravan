using System.Collections.Generic;
using IronCaravan.Collections;
using UnityEditor;
using UnityEngine;

namespace IronCaravan.Editor
{
    /// <summary>
    /// Prepares the Blender models for the Toon shader. Flat shading gives one corner several normals, and
    /// an outline pushed along those would tear open. So the average of each corner goes into the tangents.
    /// </summary>
    internal sealed class ToonModelImporter : AssetPostprocessor
    {
        public const string Folder = "Assets/_Project/Art/Models/";

        private void OnPreprocessModel()
        {
            if (!assetPath.StartsWith(Folder)) return;
            var importer = (ModelImporter)assetImporter;
            importer.materialImportMode = ModelImporterMaterialImportMode.None;
            importer.animationType = ModelImporterAnimationType.None;
            importer.importAnimation = importer.importCameras = importer.importLights = false;
            importer.importTangents = ModelImporterTangents.None;
        }

        private void OnPostprocessModel(GameObject root)
        {
            if (!assetPath.StartsWith(Folder)) return;
            foreach (MeshFilter filter in root.GetComponentsInChildren<MeshFilter>()) SmoothNormalsToTangents(filter.sharedMesh);
        }

        private static void SmoothNormalsToTangents(Mesh mesh)
        {
            Vector3[] vertices = mesh.vertices;
            int[] triangles = mesh.triangles;
            int[] corners = NumberCorners(vertices);
            var sums = new Vector3[vertices.Length];
            for (int t = 0; t < triangles.Length; t += 3)
            {
                Vector3 a = vertices[triangles[t]], b = vertices[triangles[t + 1]], c = vertices[triangles[t + 2]];
                Vector3 normal = Vector3.Cross(b - a, c - a).normalized;
                // Weighted by the angle, or a face cut into two triangles would count twice
                sums[corners[triangles[t]]] += normal * Vector3.Angle(b - a, c - a);
                sums[corners[triangles[t + 1]]] += normal * Vector3.Angle(a - b, c - b);
                sums[corners[triangles[t + 2]]] += normal * Vector3.Angle(a - c, b - c);
            }
            var tangents = new Vector4[vertices.Length];
            for (int i = 0; i < vertices.Length; i++)
            {
                Vector3 sum = sums[corners[i]];
                Vector3 n = sum.sqrMagnitude > 1e-8f ? sum.normalized : Vector3.up;
                tangents[i] = new Vector4(n.x, n.y, n.z, 1f);
            }
            mesh.tangents = tangents;
        }

        /// <summary>Vertices in the same place get the same number: sorted by place they lie side by side. O(n log n).</summary>
        private static int[] NumberCorners(Vector3[] vertices)
        {
            var cells = new Vector3Int[vertices.Length];
            var order = new int[vertices.Length];
            for (int i = 0; i < vertices.Length; i++)
            {
                cells[i] = Vector3Int.RoundToInt(vertices[i] * 500f); // 2 mm
                order[i] = i;
            }
            MergeSort.Run(order, order.Length, new ByCell { Cells = cells });

            var numbers = new int[vertices.Length];
            for (int i = 1, number = 0; i < order.Length; i++)
            {
                if (cells[order[i]] != cells[order[i - 1]]) number++;
                numbers[order[i]] = number;
            }
            return numbers;
        }

        private sealed class ByCell : IComparer<int>
        {
            public Vector3Int[] Cells;

            public int Compare(int a, int b)
            {
                Vector3Int p = Cells[a], q = Cells[b];
                return p.x != q.x ? p.x.CompareTo(q.x) : p.y != q.y ? p.y.CompareTo(q.y) : p.z.CompareTo(q.z);
            }
        }
    }
}
