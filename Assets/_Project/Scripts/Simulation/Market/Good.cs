namespace IronCaravan.Simulation
{
    /// <summary>One tradeable good. The numbers come from a GoodDefinition asset.</summary>
    public sealed class Good
    {
        public readonly int Id;
        private readonly string _name;
        public readonly int BasePrice;
        public readonly int Weight;
        public readonly int Rarity;

        /// <summary>In the language of the player.</summary>
        public string Name => Phrases.T(_name);

        public Good(int id, string name, int basePrice, int weight, int rarity)
        {
            Id = id; _name = name; BasePrice = basePrice; Weight = weight; Rarity = rarity;
        }
    }
}
