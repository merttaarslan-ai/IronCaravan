using IronCaravan.Simulation;
using UnityEngine.UIElements;
using static IronCaravan.Simulation.Phrases;

namespace IronCaravan.Runtime
{
    /// <summary>
    /// Shown while the train is near a freight stop: one row with its own key for every product, and
    /// one for the good the stop buys. Keys only, no buttons: a focused button would also react to
    /// Space, which is the brake.
    /// </summary>
    public sealed class DockPanel
    {
        private const int MaxProducts = 2; // as many as there are load keys

        private sealed class Line
        {
            public readonly VisualElement Root, Swatch = Ui.Box("swatch");
            public readonly Label Name = Ui.Text("", "strong"), Detail = Ui.Text("", "small"), Price = Ui.Text("", "price");

            public Line(string key) => Root = Ui.Box("dock-line", Ui.Text(key, "cap"), Swatch, Ui.Box("grow", Name, Detail), Price);
        }

        public readonly VisualElement Root;

        private readonly GameDirector _director;
        private readonly GameSession _session;
        private readonly Label _name = Ui.Text("", "title"), _state = Ui.Text("", "dock-state");
        private readonly Line[] _products = new Line[MaxProducts];
        private readonly Line _wanted = new Line("Q");
        private FreightStop _stop;
        private DockState _shown = DockState.Away;
        private bool _visible;
        private int _shownVersion = -1, _shownGold = -1, _shownWagons = -1;

        public DockPanel(GameDirector director)
        {
            _director = director;
            _session = director.Session;
            // The list opens when the train stands: on the move it would hide wagons and riders.
            VisualElement list = Ui.Box("dock-list", Ui.Text(T("Hold to load"), "heading"));
            for (int i = 0; i < MaxProducts; i++) list.Add((_products[i] = new Line((i + 1).ToString())).Root);
            list.Add(Ui.Text(T("Hold to sell"), "heading"));
            list.Add(_wanted.Root);
            Root = Ui.Sign("dock", _name, _state, list);
            Root.Show(false);
        }

        /// <summary>The row of a product while the list is open, or null.</summary>
        public VisualElement Row(int product) => product >= 0 && _shown >= DockState.Ready ? _products[product].Root : null;

        /// <summary>Runs every frame: text is only rebuilt when something changed.</summary>
        public void Refresh()
        {
            DockState state = _session.Journey == null || _session.Journey.IsRewinding ? DockState.Away : _session.Dock.State;
            if (state != _shown)
            {
                _shown = state;
                Root.EnableInClassList("open", state >= DockState.Ready);
                _state.text = Describe(state);
            }
            // The arrow tells the same at the place itself
            bool visible = state != DockState.Away && (state >= DockState.Ready || _session.NextStep() != GuideStep.Brake);
            if (visible != _visible) Root.Show(_visible = visible);
            if (state == DockState.Away) return;

            FreightStop stop = _session.Dock.Stop;
            if (stop == _stop && stop.Version == _shownVersion && _session.Gold == _shownGold &&
                _session.Train.Wagons.Count == _shownWagons) return;
            _stop = stop;
            _shownVersion = stop.Version;
            _shownGold = _session.Gold;
            _shownWagons = _session.Train.Wagons.Count;
            _name.text = stop.Name;
            for (int i = 0; i < MaxProducts; i++)
            {
                _products[i].Root.Show(i < stop.ProductCount);
                if (i >= stop.ProductCount) continue;
                Good good = stop.Product(i);
                Fill(_products[i], good, T("{0} here, room for {1}", stop.Waiting(i), _session.Dock.RoomFor(good)),
                    "-" + stop.LoadPrice(good));
            }
            int onBoard = _session.Dock.WantedOnBoard();
            Fill(_wanted, stop.Wanted, onBoard == 0 ? T("None on board") : T("{0} on board", onBoard), "+" + stop.UnloadPrice);
            _wanted.Root.EnableInClassList("faint", onBoard == 0);
        }

        private void Fill(Line line, Good good, string detail, string price)
        {
            line.Swatch.style.backgroundColor = _director.Definition.Goods[good.Id].CrateMaterial.color;
            line.Name.text = good.Name;
            line.Detail.text = detail;
            line.Price.text = price;
        }

        private static string Describe(DockState state)
        {
            switch (state)
            {
                case DockState.Approaching: return T("Slow down to stop here");
                case DockState.TooFast: return T("Hold Space to stop here");
                case DockState.Ready: return T("Ready to load");
                case DockState.Loading: return T("Loading");
                case DockState.Unloading: return T("Unloading");
                case DockState.NothingToLoad: return T("Wait for the next crate");
                case DockState.NoRoom: return T("No room for this good");
                case DockState.NoGold: return T("Not enough gold");
                case DockState.NothingToUnload: return T("Nothing to sell here");
                default: return "";
            }
        }
    }
}
