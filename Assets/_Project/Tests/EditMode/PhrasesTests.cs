using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using IronCaravan.Simulation;
using NUnit.Framework;
using UnityEngine;

namespace IronCaravan.Tests.EditMode
{
    public sealed class PhrasesTests
    {
        [TearDown]
        public void BackToEnglish() => Phrases.Load(null, null);

        private static void LoadTurkish() => Phrases.Load(File.ReadAllText(Path.Combine(Application.dataPath, "_Project/Data/Turkish.txt")), "tr-TR");

        [Test]
        public void WithoutATable_EverythingStaysEnglish()
        {
            Assert.That(Phrases.T("Coal"), Is.EqualTo("Coal"));
            Assert.That(Phrases.T("{0} gold", 5), Is.EqualTo("5 gold"));
        }

        [Test]
        public void WithATable_WordsAndNumbersFindTheirPlace()
        {
            Phrases.Load("# remark = no\r\n{0} of {1} = {1} icinde {0}\r\n", "tr-TR");
            Assert.That(Phrases.T("{0} of {1}", 2, 6), Is.EqualTo("6 icinde 2"));
            Assert.That(Phrases.T("unknown"), Is.EqualTo("unknown"));
            Assert.That(Phrases.Has("# remark"), Is.False);
        }

        [Test]
        public void ASentenceTranslatedTwice_IsAMistake()
        {
            Assert.Throws<System.ArgumentException>(() => Phrases.Load("a = 1\nb = 2\na = 3", "tr-TR"));
        }

        [Test]
        public void TurkishHasItsOwnLowerCase()
        {
            LoadTurkish();
            Assert.That(Phrases.Lower("\u0130pek"), Is.EqualTo("ipek"));
            Assert.That(Phrases.Compare("\u00c7ay", "Demir"), Is.LessThan(0), "C with a cedilla stands before D");
        }

        [Test]
        public void EverySentenceInTheCode_HasATranslation()
        {
            LoadTurkish();
            var missing = new List<string>();
            int seen = 0;
            foreach (string folder in new[] { "Simulation", "Runtime" })
                foreach (string file in Directory.GetFiles(Path.Combine(Application.dataPath, "_Project/Scripts", folder), "*.cs", SearchOption.AllDirectories))
                    foreach (Match m in Regex.Matches(File.ReadAllText(file), @"\bT\(""((?:[^""\\]|\\.)*)"""))
                    {
                        seen++;
                        if (!Phrases.Has(m.Groups[1].Value)) missing.Add(Path.GetFileName(file) + ": " + m.Groups[1].Value);
                    }
            Assert.That(seen, Is.GreaterThan(150));
            Assert.That(missing, Is.Empty);
        }

        [Test]
        public void Translations_KeepThePlaceholders()
        {
            foreach (string line in File.ReadAllLines(Path.Combine(Application.dataPath, "_Project/Data/Turkish.txt")))
            {
                int middle = line.IndexOf(" = ");
                if (middle < 0 || line[0] == '#') continue;
                for (int i = 0; i < 3; i++)
                    Assert.That(line.Substring(middle).Contains("{" + i + "}"), Is.EqualTo(line.Substring(0, middle).Contains("{" + i + "}")), line);
            }
        }
    }
}
