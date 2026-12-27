using System;

namespace IronCaravan.Simulation
{
    public struct DriveInput
    {
        public float Throttle;
        public bool Brake;
        public bool Rewind;
        /// <summary>Which product to load at a freight stop: 1 is the first, 0 is none.</summary>
        public int LoadProduct;
        public bool Unload;
    }

    /// <summary>One trip along one line. Step it at a fixed 50 Hz.</summary>
    public sealed class Journey
    {
        public const float ClearSpeed = 18f;
        public const float StormSpeed = 9f;
        private const float ArrivalBraking = 4f;
        private const int RewindFramesPerStep = 2;

        public readonly RailLine Line;
        public readonly int Destination;
        public readonly TrainChain Chain;
        public readonly TrainMotor Motor = new TrainMotor();
        public readonly TimeCompass Compass;
        public readonly BanditRaid Raid;

        /// <summary>The session sets this before each step: riders stay away from stops and cities.</summary>
        public bool NoNewRiders;

        private readonly WeatherMap _weather;

        public event Action Recoupled;

        public Journey(RailLine line, int destination, TrainChain chain, WeatherMap weather, BanditRaid raid)
        {
            Line = line;
            Destination = destination;
            Chain = chain;
            Raid = raid;
            _weather = weather;
            Compass = new TimeCompass(chain.Head.Value.RewindSeconds);
            Chain.PlaceHead(0f);
        }

        public bool IsRewinding { get; private set; }
        public bool HasArrived => Chain.Head.Value.Distance >= Line.Length;
        public float Progress => Math.Max(0f, Math.Min(1f, Chain.Head.Value.Distance / Line.Length));

        public void Step(float deltaTime, DriveInput input)
        {
            if (HasArrived) return;

            IsRewinding = input.Rewind && Compass.Charge > 0f;
            if (IsRewinding)
            {
                for (int i = 0; i < RewindFramesPerStep; i++) Compass.TryRewind(Chain, Motor, Raid);
                return;
            }

            float limit = (_weather.IsStormy(Line.Id) ? StormSpeed : ClearSpeed) * Chain.Head.Value.SpeedFactor * Chain.Balance();
            float remaining = Math.Max(0f, Line.Length - Chain.Head.Value.Distance);
            limit = Math.Min(limit, 2f + (float)Math.Sqrt(2f * ArrivalBraking * remaining)); // ease in
            Motor.Step(deltaTime, input.Throttle, input.Brake, Chain.TotalMass(), limit);

            float head = Chain.Head.Value.Distance + Motor.Speed * deltaTime;
            if (head < 0f) { head = 0f; Motor.Speed = 0f; }
            Chain.PlaceHead(head);
            Chain.RollDetached(deltaTime);
            if (input.Throttle < 0f && Chain.TryRecouple()) // only while backing up
            {
                Motor.Speed = 0f;
                Recoupled?.Invoke();
            }
            Raid.Step(deltaTime, Chain, Motor.Speed, NoNewRiders);
            Compass.Record(Chain, Motor, Raid);
        }
    }
}
