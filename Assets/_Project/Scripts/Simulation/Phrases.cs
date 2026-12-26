using System;
using System.Collections.Generic;
using System.Globalization;
using IronCaravan.Collections;

namespace IronCaravan.Simulation
{
    /// <summary>
    /// Every sentence of the game. The code and the assets hold the English words, and these are the
    /// keys of the table with the other language. A sentence without a translation stays English.
    /// </summary>
    public static class Phrases
    {
        private struct Entry { public string English, Words; }

        private static Entry[] s_table; // sorted by the English words. Null: English
        private static int s_count;
        private static CultureInfo s_culture = CultureInfo.InvariantCulture;

        /// <summary>One "English = other language" on each line, # starts a remark. Null goes back to English. O(n log n).</summary>
        public static void Load(string table, string culture)
        {
            s_table = null;
            s_culture = CultureInfo.InvariantCulture;
            if (table == null) return;
            s_culture = CultureInfo.GetCultureInfo(culture);
            string[] lines = table.Split('\n');
            var entries = new Entry[lines.Length];
            s_count = 0;
            foreach (string line in lines)
            {
                int middle = line.IndexOf(" = ", StringComparison.Ordinal);
                if (middle < 0 || line[0] == '#') continue;
                entries[s_count++] = new Entry { English = line.Substring(0, middle), Words = line.Substring(middle + 3).TrimEnd('\r') };
            }
            MergeSort.Run(entries, s_count, new ByEnglish());
            for (int i = 1; i < s_count; i++)
                if (entries[i].English == entries[i - 1].English) throw new ArgumentException("Translated twice: " + entries[i].English);
            s_table = entries;
        }

        public static bool Has(string english) => Find(english) >= 0;

        /// <summary>O(log n).</summary>
        public static string T(string english)
        {
            int i = Find(english);
            return i < 0 ? english : s_table[i].Words;
        }

        /// <summary>Binary search: each step halves what is left.</summary>
        private static int Find(string english)
        {
            if (s_table == null || english == null) return -1;
            int low = 0, high = s_count - 1;
            while (low <= high)
            {
                int middle = (low + high) / 2;
                int order = string.CompareOrdinal(s_table[middle].English, english);
                if (order == 0) return middle;
                if (order < 0) low = middle + 1; else high = middle - 1;
            }
            return -1;
        }

        private sealed class ByEnglish : IComparer<Entry>
        {
            public int Compare(Entry a, Entry b) => string.CompareOrdinal(a.English, b.English);
        }

        /// <summary>With {0}, {1}: the other language may put them in another order.</summary>
        public static string T(string english, params object[] values) => string.Format(T(english), values);

        /// <summary>For the middle of a sentence. Turkish has two letters i, so this needs the language.</summary>
        public static string Lower(string words) => words.ToLower(s_culture);

        public static int Compare(string a, string b) => string.Compare(a, b, s_culture, CompareOptions.None);
    }
}
