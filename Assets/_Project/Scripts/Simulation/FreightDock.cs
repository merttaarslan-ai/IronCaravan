using System;

namespace IronCaravan.Simulation
{
    public enum DockState
    {
        /// <summary>No stop on this line, or the train is nowhere near it.</summary>
        Away,
        Approaching,
        TooFast,
        Ready,
        NothingToLoad,
        NoRoom,
        NoGold,
        NothingToUnload,
        Loading,
        Unloading
    }

    /// <summary>
    /// Moves crates between a freight stop and the standing train, one by one while the key is held.
    /// A wagon holds one kind of good, or two behind a divider, as at the market.
    /// </summary>
    public sealed class FreightDock
    {
        public const float SecondsPerCrate = 0.35f;
        private const float StandingSpeed = 0.5f;
        private const float Reach = 6f;         // metres of slack before and behind the train
        private const float NoticeDistance = 90f;

        private readonly TrainChain _train;
        private float _wait;

        public FreightDock(TrainChain train) { _train = train; }

        public FreightStop Stop { get; private set; }

        /// <summary>Measured the way this train travels.</summary>
        public float Distance { get; private set; }

        public DockState State { get; private set; }

        public void Enter(FreightStop stop, float distance)
        {
            Stop = stop;
            Distance = distance;
            State = DockState.Away;
            _wait = 0f;
        }

        /// <summary>Returns the gold earned (positive) or spent (negative) in this step.</summary>
        public int Step(float deltaTime, DriveInput input, float speed, int gold)
        {
            _wait = Math.Max(0f, _wait - deltaTime);
            State = Locate(speed);
            if (State != DockState.Ready || (input.LoadProduct > 0) == input.Unload) return 0;
            int product = input.LoadProduct - 1;
            if (product >= Stop.ProductCount) return 0;

            if (_wait > 0f)
            {
                State = product >= 0 ? DockState.Loading : DockState.Unloading;
                return 0;
            }
            int change = product >= 0 ? Load(product, gold) : Unload();
            if (change != 0) _wait = SecondsPerCrate;
            return change;
        }

        private DockState Locate(float speed)
        {
            if (Stop == null) return DockState.Away;
            float head = _train.Head.Value.Distance, tail = _train.Wagons.Tail.Value.Distance;
            if (head < Distance - NoticeDistance || tail > Distance + Reach) return DockState.Away;
            if (head < Distance - Reach) return DockState.Approaching;
            return Math.Abs(speed) > StandingSpeed ? DockState.TooFast : DockState.Ready;
        }

        private int Load(int product, int gold)
        {
            Good crate = Stop.Product(product);
            if (Stop.Waiting(product) == 0) { State = DockState.NothingToLoad; return 0; }
            Wagon wagon = FindRoom(crate);
            if (wagon == null) { State = DockState.NoRoom; return 0; }
            int price = Stop.LoadPrice(crate);
            if (gold < price) { State = DockState.NoGold; return 0; }

            Stop.TryTake(product, out _);
            wagon.Load(crate, 1);
            State = DockState.Loading;
            return -price;
        }

        private int Unload()
        {
            for (var n = _train.Wagons.Tail; n != null; n = n.Prev)
            {
                if (n.Value.Take(Stop.Wanted, 1) == 0) continue;
                State = DockState.Unloading;
                return Stop.UnloadPrice;
            }
            State = DockState.NothingToUnload;
            return 0;
        }

        /// <summary>How many more crates of this good the whole train can take. O(n).</summary>
        public int RoomFor(Good good)
        {
            int crates = 0;
            for (var n = _train.Head; n != null; n = n.Next) crates += n.Value.RoomFor(good);
            return crates;
        }

        /// <summary>How many crates on board this stop would buy. O(n).</summary>
        public int WantedOnBoard()
        {
            int crates = 0;
            for (var n = _train.Head; n != null; n = n.Next) crates += n.Value.UnitsOf(Stop.Wanted);
            return crates;
        }

        /// <summary>A wagon that already carries this good comes first, then an empty one, then a free hold. O(n).</summary>
        private Wagon FindRoom(Good good)
        {
            Wagon empty = null, hold = null;
            for (var n = _train.Head; n != null; n = n.Next)
            {
                Wagon wagon = n.Value;
                if (wagon.RoomFor(good) == 0) continue;
                if (wagon.UnitsOf(good) > 0) return wagon;
                if (wagon.Units == 0) empty ??= wagon;
                else hold ??= wagon;
            }
            return empty ?? hold;
        }
    }
}
