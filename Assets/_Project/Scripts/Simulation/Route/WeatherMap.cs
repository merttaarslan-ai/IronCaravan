namespace IronCaravan.Simulation
{
    /// <summary>Salt storms per line. A stormy line counts as longer, so routes bend around it.</summary>
    public sealed class WeatherMap
    {
        public const float StormFactor = 3f;
        private readonly bool[] _stormy;

        public WeatherMap(int lineCount) { _stormy = new bool[lineCount]; }

        public bool IsStormy(int line) => _stormy[line];
        public void SetStorm(int line, bool stormy) => _stormy[line] = stormy;
        public float Factor(int line) => _stormy[line] ? StormFactor : 1f;
    }
}
