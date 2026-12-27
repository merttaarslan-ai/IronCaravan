namespace IronCaravan.Simulation
{
    public sealed class Passenger
    {
        public readonly int Id;
        public readonly string Name;
        public readonly int Fare;
        public readonly bool IsVip;
        public float Patience;

        /// <summary>Ran out of patience. The queue skips them instead of shifting everyone.</summary>
        public bool Cancelled;

        public Passenger(int id, string name, int fare, float patience, bool isVip)
        {
            Id = id; Name = name; Fare = fare; Patience = patience; IsVip = isVip;
        }
    }
}
