using IronCaravan.Simulation;
using UnityEngine.UIElements;
using static IronCaravan.Simulation.Phrases;

namespace IronCaravan.Runtime
{
    /// <summary>Shown when the game is won or lost: why, how far the player came, and what now.</summary>
    public sealed class EndScreen : UIScreen
    {
        private readonly Label _title, _reason = Ui.Text("", "reason");
        private readonly Label _cities = Ui.Text(""), _gold = Ui.Text(""), _robberies = Ui.Text("");
        private readonly Button _continue;

        public EndScreen(GameUI ui) : base(ui, "")
        {
            _title = Root.Q<Label>(className: "title");
            Root.AddToClassList("end-screen");
            Root.Add(_reason);
            Root.Add(Ui.Box("fact", Ui.Text(T("Cities connected"), "strong"), _cities));
            Root.Add(Ui.Box("fact", Ui.Text(T("Gold"), "strong"), _gold));
            Root.Add(Ui.Box("fact", Ui.Text(T("Robberies"), "strong"), _robberies));
            _continue = Ui.Button(T("Keep trading"), UI.Back);
            Root.Add(Ui.Row(Ui.Button(T("New game"), GameDirector.StartNewGame, "primary"), _continue, Ui.Button(T("Quit"), UI.Quit)));
        }

        public override void Refresh()
        {
            GameSession s = UI.Session;
            _title.text = s.IsWon ? T("Every city is back on the line") : T("The journey ends here");
            _reason.text = s.IsWon ? T("Black Devotion reached all {0} cities. You won.", s.Graph.StationCount)
                : s.Defeat == Defeat.Robbed
                    ? T("The riders got away with your wagons {0} times. No city trusts you with its cargo any more.", s.Robberies)
                    : T("You have no wagons left and not enough gold to buy one.");
            _cities.text = T("{0} of {1}", s.ConnectedCities, s.Graph.StationCount);
            _gold.text = s.Gold.ToString();
            _robberies.text = T("{0} of {1}", s.Robberies, s.MaxRobberies);
            _continue.Show(s.IsWon);
        }
    }
}
