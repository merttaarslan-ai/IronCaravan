using System;
using IronCaravan.Collections;

namespace IronCaravan.Simulation
{
    public enum BanditState { Inactive, Chasing, Cutting, Fleeing }

    public struct Bandit
    {
        public BanditState State;
        public DLNode<Wagon> Target;
        public float Distance;   // along the line
        public float SideOffset; // metres away from the rails, signed
        public float CutProgress;
        public float Speed, SideSpeed; // of the last step, so the view can carry the rider on between two steps
        public int Column;       // his own lane on the way in, 0 is the nearest to the train
        public int Rank;         // his lane when several want the same coupling: 0 is next to the train
    }

    public readonly struct BanditWave
    {
        public readonly float TriggerDistance;
        public readonly int Riders;
        public BanditWave(float triggerDistance, int riders) { TriggerDistance = triggerDistance; Riders = riders; }
    }

    /// <summary>
    /// Waves wait in a queue and ride out when the locomotive passes their trigger. A wave that rode
    /// out stays in the queue behind a cursor, so the Time Compass can put it back in O(1).
    /// </summary>
    public sealed class BanditRaid
    {
        public const int MaxBandits = 8;

        private const float RideSpeed = 9f;
        private const float RidingSide = 14f;
        private const float CuttingSide = 2.4f;
        private const float PassingSide = 8f; // outside of everyone who is already at the train
        private const float FleeingSide = 40f; // out of sight
        private const float LaneWidth = 1.7f;

        private readonly RingQueue<BanditWave> _waves = new RingQueue<BanditWave>();
        private readonly Bandit[] _bandits = new Bandit[MaxBandits];
        private readonly Random _random;

        public event Action WaveStarted;
        public event Action CouplingCut;

        public BanditRaid(Random random) { _random = random; }

        public int WavesStarted { get; private set; }
        public int Hits { get; private set; }
        public int WavesLeft => _waves.Count - WavesStarted;
        public ref readonly Bandit this[int index] => ref _bandits[index];

        public void AddWave(BanditWave wave) => _waves.Enqueue(wave);

        /// <summary>Riders who still want the train. O(riders).</summary>
        public bool HasRiders
        {
            get
            {
                for (int i = 0; i < MaxBandits; i++)
                    if (_bandits[i].State == BanditState.Chasing || _bandits[i].State == BanditState.Cutting) return true;
                return false;
            }
        }

        /// <param name="wait">Something else happens on the road: the next wave holds back.</param>
        public void Step(float deltaTime, TrainChain chain, float trainSpeed, bool wait = false)
        {
            if (!wait && WavesLeft > 0 && chain.Head.Value.Distance >= _waves[WavesStarted].TriggerDistance)
            {
                BanditWave wave = _waves[WavesStarted++];
                if (chain.Wagons.Count > 1 && !chain.IsBroken) StartWave(wave, chain);
            }

            for (int i = 0; i < MaxBandits; i++) StepBandit(ref _bandits[i], deltaTime, chain, trainSpeed);
        }

        public bool Hit(int index)
        {
            if (_bandits[index].State != BanditState.Chasing && _bandits[index].State != BanditState.Cutting)
                return false;
            _bandits[index] = default;
            Hits++;
            return true;
        }

        /// <summary>Copies every rider into one slice of the Time Compass.</summary>
        public void Save(Bandit[] into, int start) => Array.Copy(_bandits, 0, into, start, MaxBandits);

        public void Restore(Bandit[] from, int start, int wavesStarted)
        {
            Array.Copy(from, start, _bandits, 0, MaxBandits);
            WavesStarted = wavesStarted;
        }

        private void ScareAll()
        {
            for (int i = 0; i < MaxBandits; i++)
                if (_bandits[i].State != BanditState.Inactive) _bandits[i].State = BanditState.Fleeing;
        }

        private void StartWave(BanditWave wave, TrainChain chain)
        {
            for (int i = 0; i < Math.Min(wave.Riders, MaxBandits); i++)
            {
                int slot = FreeSlot();
                if (slot < 0) break;
                int steps = _random.Next(1, chain.Wagons.Count);
                var target = chain.Head;
                for (int s = 0; s < steps; s++) target = target.Next;
                float side = i % 2 == 0 ? 1f : -1f;
                int column = 0, rank = 0;
                while (IsColumnTaken(side, column)) column++;
                while (IsRankTaken(target, side, rank)) rank++;
                _bandits[slot] = new Bandit
                {
                    State = BanditState.Chasing,
                    Target = target,
                    Distance = target.Value.Distance - 12f - i * 4f,
                    SideOffset = side * (RidingSide + column * LaneWidth),
                    Column = column,
                    Rank = rank
                };
            }
            WaveStarted?.Invoke();
        }

        private bool IsColumnTaken(float side, int column)
        {
            for (int i = 0; i < MaxBandits; i++)
                if (_bandits[i].State != BanditState.Inactive && _bandits[i].State != BanditState.Fleeing &&
                    _bandits[i].SideOffset * side > 0f && _bandits[i].Column == column) return true;
            return false;
        }

        private bool IsRankTaken(DLNode<Wagon> target, float side, int rank)
        {
            for (int i = 0; i < MaxBandits; i++)
                if (_bandits[i].State != BanditState.Fleeing && _bandits[i].Target == target &&
                    _bandits[i].SideOffset * side > 0f && _bandits[i].Rank == rank) return true;
            return false;
        }

        /// <summary>A new wave must not take the place of riders who are still there. Those who flee may go. O(riders).</summary>
        private int FreeSlot()
        {
            int fleeing = -1;
            for (int i = 0; i < MaxBandits; i++)
            {
                if (_bandits[i].State == BanditState.Inactive) return i;
                if (_bandits[i].State == BanditState.Fleeing) fleeing = i;
            }
            return fleeing;
        }

        private void StepBandit(ref Bandit b, float dt, TrainChain chain, float trainSpeed)
        {
            if (b.State == BanditState.Inactive) return;
            float side = Math.Sign(b.SideOffset);

            if (b.State == BanditState.Fleeing)
            {
                b.Speed = 0f;
                b.SideSpeed = side * RideSpeed;
                b.SideOffset += b.SideSpeed * dt;
                if (Math.Abs(b.SideOffset) > FleeingSide) b = default;
                return;
            }

            float distance = b.Distance, offset = b.SideOffset;
            float coupling = b.Target.Value.Distance + chain.Spacing * 0.5f;
            float lane = CuttingSide + b.Rank * LaneWidth;
            b.Distance = Approach(b.Distance, coupling, (Math.Abs(trainSpeed) + RideSpeed) * dt);
            bool alongside = Math.Abs(b.Distance - coupling) < 0.5f; // only then he closes in
            b.SideOffset = side * Approach(Math.Abs(b.SideOffset), alongside ? lane : PassingSide + b.Column * LaneWidth, RideSpeed * 0.5f * dt);

            b.Speed = (b.Distance - distance) / dt;
            b.SideSpeed = (b.SideOffset - offset) / dt;

            bool inPlace = alongside && Math.Abs(b.SideOffset) <= lane + 0.1f;
            b.State = inPlace ? BanditState.Cutting : BanditState.Chasing;
            if (!inPlace) return;

            float seconds = b.Target.Value.CutSeconds; // the better armored of the two wagons counts
            if (b.Target.Prev != null) seconds = Math.Max(seconds, b.Target.Prev.Value.CutSeconds);
            b.CutProgress += dt / seconds;
            if (b.CutProgress < 1f) return;

            bool cut = chain.CutBefore(b.Target, trainSpeed);
            ScareAll();
            if (cut) CouplingCut?.Invoke();
        }

        private static float Approach(float value, float target, float step) =>
            Math.Abs(target - value) <= step ? target : value + Math.Sign(target - value) * step;
    }
}
