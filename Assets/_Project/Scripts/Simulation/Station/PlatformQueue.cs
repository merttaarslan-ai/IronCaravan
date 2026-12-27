using IronCaravan.Collections;

namespace IronCaravan.Simulation
{
    /// <summary>
    /// First on the platform, first to board. Arrive: amortized O(1). Tick: O(n).
    /// TryBoard: amortized O(1), every cancelled passenger is skipped only once.
    /// </summary>
    public sealed class PlatformQueue
    {
        private readonly RingQueue<Passenger> _line = new RingQueue<Passenger>(16);

        public int Waiting { get; private set; }

        /// <summary>Includes cancelled passengers that have not been skipped yet.</summary>
        public int Length => _line.Count;
        public Passenger this[int index] => _line[index];

        public void Arrive(Passenger passenger)
        {
            _line.Enqueue(passenger);
            Waiting++;
        }

        public void Tick(float deltaTime)
        {
            for (int i = 0; i < _line.Count; i++)
            {
                Passenger p = _line[i];
                if (p.Cancelled) continue;
                p.Patience -= deltaTime;
                if (p.Patience > 0f) continue;
                p.Cancelled = true;
                Waiting--;
            }
            while (_line.TryPeek(out Passenger front) && front.Cancelled) _line.Dequeue();
        }

        public bool TryBoard(out Passenger passenger)
        {
            while (_line.TryDequeue(out passenger))
            {
                if (passenger.Cancelled) continue;
                Waiting--;
                return true;
            }
            return false;
        }

        public void Clear()
        {
            _line.Clear();
            Waiting = 0;
        }
    }
}
