using System;
using IronCaravan.Collections;

namespace IronCaravan.Simulation
{
    /// <summary>
    /// Fastest route with Dijkstra: O((V + E) log V). Fewest stops with BFS: O(V + E).
    /// The work arrays are reused, so a search allocates nothing after warm-up.
    /// </summary>
    public sealed class RoutePlanner
    {
        private readonly RailGraph _graph;
        private readonly WeatherMap _weather;
        private readonly float[] _distance;
        private readonly RailLine[] _arrivedBy;
        private readonly MinHeap<int, float> _open;
        private readonly RingQueue<int> _queue;

        public RoutePlanner(RailGraph graph, WeatherMap weather)
        {
            _graph = graph;
            _weather = weather;
            _distance = new float[graph.StationCount];
            _arrivedBy = new RailLine[graph.StationCount];
            _open = new MinHeap<int, float>(graph.StationCount, station => station); // a station is its own number
            _queue = new RingQueue<int>(graph.StationCount);
        }

        /// <summary>
        /// Writes the lines to ride into <paramref name="route"/> (size it to StationCount).
        /// Returns how many, 0 when already there, or -1 when there is no way.
        /// </summary>
        public int Fastest(int start, int goal, RailLine[] route)
        {
            Search(start, goal);
            return WriteRoute(start, goal, route);
        }

        /// <summary>Storm-weighted distance, or infinity when there is no way.</summary>
        public float Cost(int start, int goal)
        {
            Search(start, goal);
            return _distance[goal];
        }

        public int FewestStops(int start, int goal, RailLine[] route)
        {
            Reset(start);
            _queue.Clear();
            _queue.Enqueue(start);
            while (_queue.TryDequeue(out int station) && station != goal)
            {
                foreach (RailLine line in _graph.LinesAt(station))
                {
                    int next = line.OtherEnd(station);
                    if (!line.IsOpen || !float.IsPositiveInfinity(_distance[next])) continue;
                    _distance[next] = _distance[station] + 1f;
                    _arrivedBy[next] = line;
                    _queue.Enqueue(next);
                }
            }
            return WriteRoute(start, goal, route);
        }

        private void Search(int start, int goal)
        {
            Reset(start);
            _open.Clear();
            _open.Push(start, 0f);
            while (_open.TryPop(out int station, out _) && station != goal)
            {
                foreach (RailLine line in _graph.LinesAt(station))
                {
                    if (!line.IsOpen) continue;
                    int next = line.OtherEnd(station);
                    float alternative = _distance[station] + line.Length * _weather.Factor(line.Id);
                    if (alternative >= _distance[next]) continue;
                    _distance[next] = alternative;
                    _arrivedBy[next] = line;
                    if (!_open.TryUpdatePriority(next, alternative)) _open.Push(next, alternative);
                }
            }
        }

        private void Reset(int start)
        {
            Array.Fill(_distance, float.PositiveInfinity);
            Array.Clear(_arrivedBy, 0, _arrivedBy.Length);
            _distance[start] = 0f;
        }

        private int WriteRoute(int start, int goal, RailLine[] route)
        {
            if (float.IsPositiveInfinity(_distance[goal])) return -1;
            int count = 0;
            for (int s = goal; s != start; s = _arrivedBy[s].OtherEnd(s)) count++;
            int i = count;
            for (int s = goal; s != start; s = _arrivedBy[s].OtherEnd(s)) route[--i] = _arrivedBy[s];
            return count;
        }
    }
}
