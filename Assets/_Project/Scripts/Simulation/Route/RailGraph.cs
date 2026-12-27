namespace IronCaravan.Simulation
{
    public sealed class RailLine
    {
        public readonly int Id, A, B;
        public readonly float Length;
        public bool IsOpen;

        public RailLine(int id, int a, int b, float length, bool isOpen = true)
        {
            Id = id; A = a; B = b; Length = length; IsOpen = isOpen;
        }

        public int OtherEnd(int station) => station == A ? B : A;
    }

    /// <summary>Stations and the two-way lines between them, as adjacency arrays. O(V + E) memory.</summary>
    public sealed class RailGraph
    {
        private readonly RailLine[] _lines;
        private readonly RailLine[][] _byStation;

        public RailGraph(int stationCount, RailLine[] lines)
        {
            _lines = lines;
            var degree = new int[stationCount];
            foreach (RailLine l in lines) { degree[l.A]++; degree[l.B]++; }
            _byStation = new RailLine[stationCount][];
            for (int i = 0; i < stationCount; i++) _byStation[i] = new RailLine[degree[i]];
            foreach (RailLine l in lines)
            {
                _byStation[l.A][--degree[l.A]] = l;
                _byStation[l.B][--degree[l.B]] = l;
            }
        }

        public int StationCount => _byStation.Length;
        public int LineCount => _lines.Length;
        public RailLine Line(int id) => _lines[id];

        /// <summary>Do not modify: this is the graph's own array, so reading it costs nothing.</summary>
        public RailLine[] LinesAt(int station) => _byStation[station];
    }
}
