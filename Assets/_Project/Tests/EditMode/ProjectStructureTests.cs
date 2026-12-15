using System.IO;
using NUnit.Framework;
using UnityEngine;

namespace IronCaravan.Tests.EditMode
{
    /// <summary>Guards the layer rule: Runtime -> Simulation -> Collections, never upward.</summary>
    public sealed class ProjectStructureTests
    {
        [System.Serializable]
        private sealed class AsmdefData
        {
            public string[] references;
            public bool noEngineReferences;
        }

        private static AsmdefData Load(string folder, string assembly)
        {
            string path = Path.Combine(
                Application.dataPath, "_Project/Scripts", folder, assembly + ".asmdef");
            return JsonUtility.FromJson<AsmdefData>(File.ReadAllText(path));
        }

        [TestCase("Collections", "Game.Collections")]
        [TestCase("Simulation", "Game.Simulation")]
        public void CoreAssembly_HasNoUnityDependency(string folder, string assembly)
        {
            Assert.That(Load(folder, assembly).noEngineReferences, Is.True);
        }

        [Test]
        public void Collections_DependsOnNothing()
        {
            Assert.That(Load("Collections", "Game.Collections").references, Is.Empty);
        }

        [Test]
        public void Simulation_DependsOnlyOnCollections()
        {
            Assert.That(Load("Simulation", "Game.Simulation").references,
                Is.EqualTo(new[] { "Game.Collections" }));
        }
    }
}
