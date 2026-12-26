using IronCaravan.Simulation;
using UnityEngine.UIElements;
using static IronCaravan.Simulation.Phrases;

namespace IronCaravan.Runtime
{
    /// <summary>The sign of the city: what can be done here, and one big way out.</summary>
    public sealed class StationScreen : UIScreen
    {
        private sealed class Task
        {
            public readonly Label Status = Ui.Text("", "small");
            public readonly VisualElement Root;

            public Task(string name, Button button) =>
                Root = Ui.Box("task", Ui.Box("grow", Ui.Text(name, "strong"), Status), button);
        }

        private readonly Label _title, _note = Ui.Text("", "note");
        private readonly Button _boardAll, _market, _depart;
        private readonly Task _passengers, _cargo, _train, _canyon;
        private readonly Label _keeper = Ui.Text("", "strong"), _words = Ui.Text("", "words");
        private readonly VisualElement _face = Ui.Box("face"), _message;

        public StationScreen(GameUI ui) : base(ui, "")
        {
            _title = Root.Q<Label>(className: "title");
            Root.AddToClassList("station");
            _boardAll = Ui.Button(T("Board all"), BoardAll);
            _passengers = new Task(T("Passengers"), _boardAll);
            _cargo = new Task(T("Cargo"), _market = Ui.Button(T("Market"), () => UI.Open(UI.Market)));
            _train = new Task(T("Train"), Ui.Button(T("Workshop"), () => UI.Open(UI.Workshop)));
            _canyon = new Task(T("Closed line"), Ui.Button(T("Lay track"), () => UI.Open(UI.Canyon)));
            _canyon.Status.text = T("The canyon track is missing");
            Root.Add(_note);
            foreach (Task task in new[] { _passengers, _cargo, _train, _canyon }) Root.Add(task.Root);
            Root.Add(_depart = Ui.Button(T("Depart"), () => UI.Open(UI.Map), "depart"));

            // Hangs beside the board, not on it
            _message = Ui.Sign("message", _face, Ui.Box("grow", _keeper, _words));
            Root.hierarchy.Add(_message);
        }

        public override Button GuideTarget(GuideStep step) =>
            step == GuideStep.Board ? _boardAll : step == GuideStep.Depart ? _depart : _market;

        public override void Refresh()
        {
            GameSession s = UI.Session;
            _title.text = s.StationName(s.Station);
            _note.text = UI.ArrivalNote;
            _note.Show(UI.ArrivalNote != "");

            int seats = 0, empty = 0, loaded = 0;
            for (var n = s.Train.Head; n != null; n = n.Next)
            {
                if (n.Value.Kind == WagonKind.Passenger) seats += n.Value.Capacity - n.Value.Passengers;
                else if (n.Value.IsEmptyCargo) empty++;
                else if (n.Value.Kind == WagonKind.Cargo) loaded++;
            }

            int waiting = s.Platform.Waiting + s.Vips.Waiting;
            _passengers.Status.text = seats == 1 ? T("{0} waiting, 1 free seat", waiting) : T("{0} waiting, {1} free seats", waiting, seats);
            _boardAll.SetEnabled(seats > 0 && waiting > 0);
            _cargo.Status.text = empty > 0 ? (empty == 1 ? T("1 empty wagon") : T("{0} empty wagons", empty))
                : loaded > 0 ? T("All wagons loaded") : T("No cargo wagon");
            _train.Status.text = T("{0} of {1} wagons", s.Train.Wagons.Count - 1, TrainChain.MaxWagons - 1);

            bool closedLine = false;
            foreach (RailLine line in s.Graph.LinesAt(s.Station)) closedLine |= !line.IsOpen;
            _canyon.Root.Show(closedLine);

            ShowWords(s);
        }

        /// <summary>The keeper of the city talks, and tells which good is wanted here.</summary>
        private void ShowWords(GameSession s)
        {
            StationDefinition city = UI.Director.Definition.Stations[s.Station];
            Good wanted = s.WantedAt(s.Station);
            _keeper.text = city.KeeperName;
            _face.style.backgroundImage = city.KeeperFace;
            _words.text = wanted == null ? T(city.KeeperLine) : T(city.KeeperLine) + "\n" + T("I pay extra for {0}.", Lower(wanted.Name));
        }

        private void BoardAll()
        {
            while (UI.Session.TryBoard(out _)) { }
            UI.Director.NotifyChanged();
        }
    }
}
