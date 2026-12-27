using IronCaravan.Collections;

namespace IronCaravan.Simulation
{
    /// <summary>The governor jumps the line. Lower rank boards first, ties by arrival. O(log n).</summary>
    public sealed class VipLine
    {
        private readonly MinHeap<Passenger, int> _line = new MinHeap<Passenger, int>();

        public int Waiting => _line.Count;
        public void Arrive(Passenger passenger, int rank) => _line.Push(passenger, rank);
        public bool TryBoard(out Passenger passenger) => _line.TryPop(out passenger, out _);
        public bool TryPeek(out Passenger passenger) => _line.TryPeek(out passenger, out _);
        public void Clear() => _line.Clear();
    }
}
