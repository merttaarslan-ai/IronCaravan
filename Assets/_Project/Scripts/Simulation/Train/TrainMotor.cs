using System;

namespace IronCaravan.Simulation
{
    /// <summary>Speed of the locomotive. Throttle runs from -1 (reverse) to 1.</summary>
    public sealed class TrainMotor
    {
        private const float PullForce = 260f;
        private const float BrakeStrength = 9f;
        private const float RollingFriction = 0.8f;
        private const float ReverseLimit = 5f;

        public float Speed;

        public void Step(float deltaTime, float throttle, bool brake, float mass, float topSpeed)
        {
            float acceleration = Math.Min(PullForce / mass, 6f);

            if (brake) Speed = MoveTowards(Speed, 0f, BrakeStrength * deltaTime);
            else if (Speed > topSpeed) Speed = MoveTowards(Speed, topSpeed, BrakeStrength * deltaTime);
            else if (throttle > 0f) Speed = Math.Min(topSpeed, Speed + throttle * acceleration * deltaTime);
            else if (throttle < 0f && Speed > 0f) Speed = MoveTowards(Speed, 0f, BrakeStrength * deltaTime);
            else if (throttle < 0f) Speed += throttle * acceleration * deltaTime;
            else Speed = MoveTowards(Speed, 0f, RollingFriction * deltaTime);

            if (Speed < -ReverseLimit) Speed = -ReverseLimit;
        }

        private static float MoveTowards(float value, float target, float step) =>
            Math.Abs(target - value) <= step ? target : value + Math.Sign(target - value) * step;
    }
}
