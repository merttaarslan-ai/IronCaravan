using System;
using System.Collections.Generic;
using IronCaravan.Collections;

namespace IronCaravan.Simulation
{
    public enum MarketColumn { Name, Price, Weight, Rarity }

    public readonly struct MarketRow
    {
        public readonly Good Good;
        public readonly int Price;
        public MarketRow(Good good, int price) { Good = good; Price = price; }

        /// <summary>How much cheaper than usual, per unit of weight.</summary>
        public float Value => (float)(Good.BasePrice - Price) / Good.Weight;
    }

    /// <summary>
    /// Market table. Merge sort is stable: sort by price, then by rarity, and equal
    /// rarities stay ordered by price. SortBy: O(n log n).
    /// </summary>
    public sealed class MarketBoard
    {
        private readonly MarketRow[] _rows;
        private readonly RowComparer _comparer = new RowComparer();

        public MarketBoard(MarketRow[] rows) { _rows = rows; }

        public int Count => _rows.Length;
        public MarketRow this[int index] => _rows[index];
        public MarketColumn SortedBy => _comparer.Column;
        public bool Descending => _comparer.Descending;

        public void SortBy(MarketColumn column, bool descending)
        {
            _comparer.Column = column;
            _comparer.Descending = descending;
            MergeSort.Run(_rows, _rows.Length, _comparer);
        }

        public int PriceOf(Good good)
        {
            for (int i = 0; i < _rows.Length; i++)
                if (_rows[i].Good == good) return _rows[i].Price;
            throw new ArgumentException("This market does not trade " + good.Name + ".");
        }

        /// <summary>Auto-Load order: best value per weight first. The caller fills wagons greedily.</summary>
        public MarketRow[] BestValueFirst()
        {
            var rows = (MarketRow[])_rows.Clone();
            MergeSort.Run(rows, rows.Length, ByValue.Instance);
            return rows;
        }

        private sealed class RowComparer : IComparer<MarketRow>
        {
            public MarketColumn Column;
            public bool Descending;

            public int Compare(MarketRow a, MarketRow b)
            {
                int c;
                switch (Column)
                {
                    case MarketColumn.Price: c = a.Price.CompareTo(b.Price); break;
                    case MarketColumn.Weight: c = a.Good.Weight.CompareTo(b.Good.Weight); break;
                    case MarketColumn.Rarity: c = a.Good.Rarity.CompareTo(b.Good.Rarity); break;
                    default: c = Phrases.Compare(a.Good.Name, b.Good.Name); break;
                }
                return Descending ? -c : c;
            }
        }

        private sealed class ByValue : IComparer<MarketRow>
        {
            public static readonly ByValue Instance = new ByValue();
            public int Compare(MarketRow a, MarketRow b) => b.Value.CompareTo(a.Value);
        }
    }
}
