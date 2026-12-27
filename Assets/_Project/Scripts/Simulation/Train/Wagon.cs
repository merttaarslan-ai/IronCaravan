using System;

namespace IronCaravan.Simulation
{
    public enum WagonKind { Locomotive, Cargo, Armored, Passenger }

    /// <summary>What a wagon gets when it goes up one level. Zero: this stays as it was.</summary>
    [Serializable]
    public struct WagonUpgrade
    {
        public int Price;
        public int Capacity;
        /// <summary>A divider: two goods share the room of one cargo wagon.</summary>
        public bool TwoHolds;
        /// <summary>How long a rider needs for a coupling next to this wagon.</summary>
        public float CutSeconds;
        /// <summary>VIPs pay their fare this many times.</summary>
        public int VipFare;
        public float SpeedFactor;
        /// <summary>How far back the Time Compass reaches.</summary>
        public float RewindSeconds;
    }

    /// <summary>Runtime state of one wagon. The fixed numbers come from a WagonDefinition asset.</summary>
    public sealed class Wagon
    {
        public const float CutSecondsPlain = 4f, CutSecondsArmored = 10f;

        public readonly int Id;
        public readonly WagonKind Kind;
        public readonly float EmptyMass;

        /// <summary>Position along the line, in metres.</summary>
        public float Distance;

        /// <summary>The first hold. It is empty only when the whole wagon is empty.</summary>
        public Good Cargo;
        public int Units;

        /// <summary>The hold behind the divider.</summary>
        public Good SecondCargo { get; private set; }
        public int SecondUnits { get; private set; }

        public int Passengers;
        public int Fares;

        public Wagon(int id, WagonKind kind, float emptyMass, int capacity)
        {
            Id = id;
            Kind = kind;
            EmptyMass = emptyMass;
            Capacity = capacity;
            CutSeconds = kind == WagonKind.Armored ? CutSecondsArmored : CutSecondsPlain;
        }

        public int Level { get; private set; } = 1;
        public int Capacity { get; private set; }
        public bool HasTwoHolds { get; private set; }
        public float CutSeconds { get; private set; }
        public int VipFare { get; private set; } = 1;
        public float SpeedFactor { get; private set; } = 1f;
        public float RewindSeconds { get; private set; } = TimeCompass.DefaultSeconds;

        public int LoadWeight => (Units == 0 ? 0 : Units * Cargo.Weight) + (SecondUnits == 0 ? 0 : SecondUnits * SecondCargo.Weight);
        public float Mass => EmptyMass + LoadWeight + Passengers * 0.1f;
        public bool HasFreeSeat => Kind == WagonKind.Passenger && Passengers < Capacity;
        public bool IsEmptyCargo => Kind == WagonKind.Cargo && Units == 0;

        public void Upgrade(in WagonUpgrade to)
        {
            Level++;
            if (to.Capacity > 0) Capacity = to.Capacity;
            if (to.CutSeconds > 0f) CutSeconds = to.CutSeconds;
            if (to.VipFare > 0) VipFare = to.VipFare;
            if (to.SpeedFactor > 0f) SpeedFactor = to.SpeedFactor;
            if (to.RewindSeconds > 0f) RewindSeconds = to.RewindSeconds;
            HasTwoHolds |= to.TwoHolds;
        }

        public int UnitsOf(Good good) =>
            good == null ? 0 : (Units > 0 && Cargo == good ? Units : 0) + (SecondUnits > 0 && SecondCargo == good ? SecondUnits : 0);

        /// <summary>How many more crates of this good fit. Both holds share the capacity.</summary>
        public int RoomFor(Good good)
        {
            if (Kind != WagonKind.Cargo) return 0;
            bool hold = Units == 0 || Cargo == good || (HasTwoHolds && (SecondUnits == 0 || SecondCargo == good));
            return hold ? (Capacity - LoadWeight) / good.Weight : 0;
        }

        /// <summary>Ask <see cref="RoomFor"/> first.</summary>
        public void Load(Good good, int units)
        {
            if (Units == 0 || Cargo == good)
            {
                Cargo = good;
                Units += units;
                return;
            }
            SecondCargo = good;
            SecondUnits += units;
        }

        /// <summary>Takes out as many as there are, up to the number asked for. Returns that number.</summary>
        public int Take(Good good, int units)
        {
            if (SecondUnits > 0 && SecondCargo == good)
            {
                units = Math.Min(units, SecondUnits);
                SecondUnits -= units;
                if (SecondUnits == 0) SecondCargo = null;
                return units;
            }
            if (Units == 0 || Cargo != good) return 0;
            units = Math.Min(units, Units);
            Units -= units;
            if (Units > 0) return units;
            Cargo = SecondCargo; // what is left moves up, so the first hold tells if the wagon is empty
            Units = SecondUnits;
            SecondCargo = null;
            SecondUnits = 0;
            return units;
        }

        public void Unload()
        {
            Cargo = SecondCargo = null;
            Units = SecondUnits = 0;
        }
    }
}
