using System;

namespace IronCaravan.Simulation
{
    public enum TrackCell : byte { Empty, Rock, Track, Start, Goal }

    /// <summary>The canyon floor. S = start, G = goal, # = rock, . = empty.</summary>
    public sealed class TrackGrid
    {
        private readonly TrackCell[] _cells;

        public readonly int Width, Height, TrackLimit;
        public readonly int StartIndex, GoalIndex;
        public int TrackCount { get; private set; }

        public TrackGrid(string[] rows, int trackLimit)
        {
            Height = rows.Length;
            Width = rows[0].Length;
            TrackLimit = trackLimit;
            _cells = new TrackCell[Width * Height];
            for (int i = 0; i < _cells.Length; i++)
            {
                char c = rows[i / Width][i % Width];
                _cells[i] = c == '#' ? TrackCell.Rock : c == 'S' ? TrackCell.Start
                    : c == 'G' ? TrackCell.Goal : TrackCell.Empty;
                if (c == 'S') StartIndex = i;
                if (c == 'G') GoalIndex = i;
            }
        }

        public int CellCount => _cells.Length;
        public TrackCell this[int index] => _cells[index];

        public bool CanLay(int index) => _cells[index] == TrackCell.Empty && TrackCount < TrackLimit;
        public bool CanClear(int index) => _cells[index] == TrackCell.Track;

        internal void Set(int index, TrackCell cell)
        {
            if (_cells[index] == TrackCell.Track) TrackCount--;
            if (cell == TrackCell.Track) TrackCount++;
            _cells[index] = cell;
        }

        /// <summary>Neighbour 0-3 (left, right, up, down), or -1 outside the grid.</summary>
        public int Neighbour(int index, int side)
        {
            int x = index % Width, y = index / Width;
            switch (side)
            {
                case 0: return x > 0 ? index - 1 : -1;
                case 1: return x < Width - 1 ? index + 1 : -1;
                case 2: return y > 0 ? index - Width : -1;
                case 3: return y < Height - 1 ? index + Width : -1;
                default: throw new ArgumentOutOfRangeException(nameof(side));
            }
        }
    }
}
