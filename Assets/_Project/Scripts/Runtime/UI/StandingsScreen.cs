using IronCaravan.Simulation;
using UnityEngine.UIElements;
using static IronCaravan.Simulation.Phrases;

namespace IronCaravan.Runtime
{
    /// <summary>The richest caravans out of 10,000, and where the player stands.</summary>
    public sealed class StandingsScreen : UIScreen
    {
        private readonly VisualElement _rows = new VisualElement();

        public StandingsScreen(GameUI ui) : base(ui, T("Standings"), true)
        {
            Root.Add(_rows);
            Root.Add(Ui.Button(T("Back"), UI.Back, "quiet"));
        }

        public override void Refresh()
        {
            Leaderboard board = UI.Session.Leaderboard;
            _rows.Clear();
            for (int i = 0; i < 10; i++) Add(i + 1, board[i]);
            if (board.PlayerRank > 10) Add(board.PlayerRank, board[board.PlayerRank - 1]);
            _rows.Add(Ui.Text(T("Updated when you sell cargo or reach a city."), "note"));
        }

        private void Add(int rank, LeaderboardRow row) => _rows.Add(Ui.Row(
            Ui.Text(rank + ".", "grow"), Ui.Text(T(row.Name), "grow"), Ui.Text(T("{0} gold", row.Gold), "grow")));
    }
}
