using System;
using System.Collections.Generic;
using IronCaravan.Collections;

namespace IronCaravan.Simulation
{
    public struct ManifestEntry
    {
        public Good Good;
        public int Units;
    }

    /// <summary>
    /// What the caravan carries, most valuable first. Goods arrive one by one, so the list is
    /// always nearly sorted: insertion sort finishes in O(n).
    /// </summary>
    public sealed class CargoManifest
    {
        private static readonly IComparer<ManifestEntry> ByWorth = new WorthDescending();
        private ManifestEntry[] _entries = new ManifestEntry[8];

        public int Count { get; private set; }
        public ManifestEntry this[int index] => _entries[index];

        public void Add(Good good, int units)
        {
            int i = 0;
            while (i < Count && _entries[i].Good != good) i++;
            if (i == Count)
            {
                if (Count == _entries.Length) Array.Resize(ref _entries, Count * 2);
                _entries[Count++] = new ManifestEntry { Good = good };
            }
            _entries[i].Units += units;
            InsertionSort.Run(_entries, Count, ByWorth);
        }

        public void Clear()
        {
            Array.Clear(_entries, 0, Count);
            Count = 0;
        }

        private sealed class WorthDescending : IComparer<ManifestEntry>
        {
            public int Compare(ManifestEntry a, ManifestEntry b) =>
                (b.Units * b.Good.BasePrice).CompareTo(a.Units * a.Good.BasePrice);
        }
    }
}
