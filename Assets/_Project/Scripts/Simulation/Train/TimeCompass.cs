using IronCaravan.Collections;

namespace IronCaravan.Simulation
{
    /// <summary>
    /// Rewinds the last seconds of the train and the riders. Record and TryRewind: O(wagons + riders),
    /// no allocation. Their records sit in flat arrays; each frame owns a fixed slice of each.
    /// </summary>
    public sealed class TimeCompass
    {
        public const float DefaultSeconds = 10f;
        private const int FramesPerSecond = 50;

        private struct Frame
        {
            public float Speed, DetachedSpeed;
            public int Coupled, Total, Slice, WavesStarted;
        }

        private struct WagonRecord
        {
            public DLNode<Wagon> Node;
            public float Distance;
        }

        private readonly RingBuffer<Frame> _frames;
        private readonly WagonRecord[] _records;
        private readonly Bandit[] _riders;
        private int _nextSlice;

        public TimeCompass(float seconds = DefaultSeconds)
        {
            Capacity = (int)(seconds * FramesPerSecond);
            _frames = new RingBuffer<Frame>(Capacity);
            _records = new WagonRecord[Capacity * TrainChain.MaxWagons];
            _riders = new Bandit[Capacity * BanditRaid.MaxBandits];
        }

        /// <summary>In frames.</summary>
        public int Capacity { get; }

        public float Charge => (float)_frames.Count / Capacity;

        public void Record(TrainChain chain, TrainMotor motor, BanditRaid raid)
        {
            int slot = _nextSlice * TrainChain.MaxWagons;
            int start = slot;
            for (var n = chain.Wagons.Head; n != null; n = n.Next) Write(slot++, n);
            int coupled = slot - start;
            for (var n = chain.Detached.Head; n != null; n = n.Next) Write(slot++, n);

            raid.Save(_riders, _nextSlice * BanditRaid.MaxBandits);
            _frames.PushBack(new Frame
            {
                Speed = motor.Speed,
                DetachedSpeed = chain.DetachedSpeed,
                Coupled = coupled,
                Total = slot - start,
                Slice = _nextSlice,
                WavesStarted = raid.WavesStarted
            });
            _nextSlice = (_nextSlice + 1) % Capacity;
        }

        public bool TryRewind(TrainChain chain, TrainMotor motor, BanditRaid raid)
        {
            if (!_frames.TryPopBack(out Frame frame)) return false;
            _nextSlice = frame.Slice; // this slice is free again

            motor.Speed = frame.Speed;
            raid.Restore(_riders, frame.Slice * BanditRaid.MaxBandits, frame.WavesStarted);
            chain.DetachedSpeed = frame.DetachedSpeed;
            chain.Wagons.Clear();
            chain.Detached.Clear();
            int start = frame.Slice * TrainChain.MaxWagons;
            for (int i = 0; i < frame.Total; i++)
            {
                WagonRecord record = _records[start + i];
                record.Node.Value.Distance = record.Distance;
                (i < frame.Coupled ? chain.Wagons : chain.Detached).AddLast(record.Node);
            }
            return true;
        }

        public void Clear()
        {
            _frames.Clear();
            _nextSlice = 0;
        }

        private void Write(int slot, DLNode<Wagon> node)
        {
            _records[slot].Node = node;
            _records[slot].Distance = node.Value.Distance;
        }
    }
}
