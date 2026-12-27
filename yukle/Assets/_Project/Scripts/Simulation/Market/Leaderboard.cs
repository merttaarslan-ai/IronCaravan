using System;
using System.Collections.Generic;
using IronCaravan.Collections;

namespace IronCaravan.Simulation
{
    public struct LeaderboardRow
    {
        public string Name;
        public int Gold;
        public bool IsPlayer;
    }

    /// <summary>10,000 rival caravans and the player. Quick sort, in place: average O(n log n).</summary>
    public sealed class Leaderboard
    {
        private static readonly string[] Names =
            { "Albert", "Beatrice", "Charles", "Dorothy", "Edwin", "Florence", "George", "Harriet", "Irene", "James" };

        private readonly LeaderboardRow[] _rows;

        public Leaderboard(int rivals, int seed)
        {
            var random = new Random(seed);
            _rows = new LeaderboardRow[rivals + 1];
            for (int i = 0; i < rivals; i++)
            {
                double luck = random.NextDouble();
                _rows[i] = new LeaderboardRow
                {
                    Name = Names[random.Next(Names.Length)] + " " + (i + 1),
                    Gold = (int)(luck * luck * luck * 6000)
                };
            }
            _rows[rivals] = new LeaderboardRow { Name = "Nevra (you)", IsPlayer = true };
            PlayerRank = rivals + 1;
        }

        public int Count => _rows.Length;
        public LeaderboardRow this[int index] => _rows[index];

        /// <summary>1 is the top.</summary>
        public int PlayerRank { get; private set; }

        public void Update(int playerGold)
        {
            _rows[PlayerRank - 1].Gold = playerGold;
            QuickSort.Run(_rows, _rows.Length, RichestFirst.Instance);
            for (int i = 0; i < _rows.Length; i++)
                if (_rows[i].IsPlayer) { PlayerRank = i + 1; return; }
        }

        private sealed class RichestFirst : IComparer<LeaderboardRow>
        {
            public static readonly RichestFirst Instance = new RichestFirst();
            public int Compare(LeaderboardRow a, LeaderboardRow b) => b.Gold.CompareTo(a.Gold);
        }
    }
}
