using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;

namespace IronCaravan.Tests.EditMode
{
    /// <summary>Team contract rule 1: built-in collections and sorting are banned in gameplay code. Here that means all of them.</summary>
    public sealed class BannedApiTests
    {
        private static readonly Regex Banned = new Regex(
            @"\b(Stack|Queue|LinkedList|PriorityQueue|SortedList|SortedSet|SortedDictionary|Dictionary|HashSet|List)\s*<" +
            @"|\.Sort\s*\(|\bOrderBy(Descending)?\b|\bSystem\.(Linq|Reflection)\b");

        private static readonly Regex Comments = new Regex(@"//[^\n]*|/\*.*?\*/", RegexOptions.Singleline);

        [Test]
        public void GameplayCode_UsesNoBannedCollections()
        {
            var found = new List<string>();
            foreach (string folder in new[] { "Collections", "Simulation", "Runtime" })
            {
                string root = Path.Combine(Application.dataPath, "_Project/Scripts", folder);
                foreach (string file in Directory.GetFiles(root, "*.cs", SearchOption.AllDirectories))
                {
                    string code = Comments.Replace(File.ReadAllText(file), "");
                    foreach (Match m in Banned.Matches(code))
                        found.Add(Path.GetFileName(file) + ": " + m.Value);
                }
            }
            Assert.That(found, Is.Empty);
        }

        [Test]
        public void EditorCode_UsesNoLinqReflectionOrDictionary()
        {
            var found = new List<string>();
            foreach (string file in Directory.GetFiles(Path.Combine(Application.dataPath, "_Project/Scripts/Editor"), "*.cs"))
                foreach (Match m in Regex.Matches(Comments.Replace(File.ReadAllText(file), ""), @"\bSystem\.(Linq|Reflection)\b|\bDictionary\s*<"))
                    found.Add(Path.GetFileName(file) + ": " + m.Value);
            Assert.That(found, Is.Empty);
        }

        [TestCase("new Stack<int>()", true)]
        [TestCase("new Dictionary<int, int>()", true)]
        [TestCase("new List<int>()", true)]
        [TestCase("list.Sort();", true)]
        [TestCase("rows.OrderBy(r => r)", true)]
        [TestCase("new ArrayStack<int>()", false)]
        [TestCase("new DoublyLinkedList<int>()", false)]
        public void Pattern_CatchesOnlyBannedCalls(string code, bool banned)
        {
            Assert.That(Banned.IsMatch(code), Is.EqualTo(banned));
        }
    }
}
