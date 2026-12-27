using IronCaravan.Collections;
using IronCaravan.Simulation;
using UnityEngine.UIElements;
using static IronCaravan.Simulation.Phrases;

namespace IronCaravan.Runtime
{
    /// <summary>Upgrade phase: the train on top, below it the three levels of the wagon that is picked.</summary>
    public sealed class WorkshopScreen : UIScreen
    {
        private const int Levels = 3;

        private sealed class Stage
        {
            public readonly VisualElement Picture = Ui.Box("stage-picture"), Dot = Ui.Box("stage-dot"), Leg = Ui.Box("stage-leg");
            public readonly Label What = Ui.Text("", "strong"), State = Ui.Text("", "small");
            public readonly VisualElement Root;
            public Stage() { Root = Ui.Box("stage", Picture, Leg, Dot, What, State); }
        }

        private readonly VisualElement _train = Ui.Box("consist"), _levels = new VisualElement(), _shop = new VisualElement();
        private readonly Label _name = Ui.Text("", "wagon-name"), _load = Ui.Text("", "small"), _balance = Ui.Text("", "note");
        private readonly Stage[] _stages = new Stage[Levels];
        private readonly Button _upgrade, _forward, _back, _swap;
        private DLNode<Wagon> _selected;
        private bool _buying;

        public WorkshopScreen(GameUI ui) : base(ui, T("Workshop"), true)
        {
            Root.AddToClassList("wide-board");
            Root.Add(_train);

            _name.AddToClassList("grow");
            VisualElement stages = Ui.Box("stages");
            for (int i = 0; i < Levels; i++) stages.Add((_stages[i] = new Stage()).Root);
            _stages[0].Leg.Show(false); // the line begins at the first stop
            _upgrade = Ui.Button("", () => Change(UI.Session.TryUpgrade(_selected.Value)), "upgrade");
            _forward = Ui.Button(T("Move forward"), () => Change(UI.Session.Train.MoveForward(_selected)));
            _back = Ui.Button(T("Move back"), () => Change(UI.Session.Train.MoveBack(_selected)));
            _levels.Add(Ui.Row(_name, _load));
            _levels.Add(stages);
            _levels.Add(_upgrade);
            VisualElement order = Ui.Row(_forward, _back,
                Ui.Button(T("Heaviest first"), () => { UI.Session.Train.AutoArrange(); Change(true); }),
                Ui.Button(T("Reverse the order"), () => { UI.Session.Train.TurnAround(); Change(true); }));
            order.AddToClassList("order");
            _levels.Add(order);
            _levels.Add(_balance);
            Root.Add(_levels);
            Root.Add(_shop);

            _swap = Ui.Button("", () => { _buying = !_buying; Refresh(); });
            VisualElement foot = Ui.Row(Ui.Button(T("Back"), UI.Back), _swap);
            foot.AddToClassList("foot");
            Root.Add(foot);
        }

        public override void Refresh()
        {
            TrainChain train = UI.Session.Train;
            bool found = false;
            for (var n = train.Head; n != null; n = n.Next) found |= n == _selected;
            if (!found) _selected = train.Wagons.Tail;

            _train.Clear();
            for (var n = train.Head; n != null; n = n.Next) _train.Add(MakeCar(n));
            _levels.Show(!_buying);
            _shop.Show(_buying);
            _swap.text = _buying ? T("Upgrade wagons") : T("Buy a new wagon");
            if (_buying) ShowShop(train);
            else ShowLevels(train);
        }

        private void ShowLevels(TrainChain train)
        {
            Wagon wagon = _selected.Value;
            WagonDefinition definition = UI.Director.Definition.WagonOf(wagon.Kind);
            _name.text = T("{0}, level {1}", NameOf(wagon.Kind), wagon.Level);
            _load.text = LoadOf(wagon);
            for (int i = 0; i < Levels; i++)
            {
                int level = i + 1, price = i == 0 ? 0 : definition.Upgrades[i - 1].Price, missing = price - UI.Session.Gold;
                Stage stage = _stages[i];
                stage.Picture.style.backgroundImage = definition.PictureOf(level);
                stage.What.text = WhatOf(definition, level);
                stage.State.text = level < wagon.Level ? T("Fitted") : level == wagon.Level ? T("Now")
                    : level > wagon.Level + 1 ? T("Later, {0} gold", price)
                    : missing > 0 ? T("{0} gold, {1} short", price, missing) : T("{0} gold", price);
                stage.Root.EnableInClassList("done", level <= wagon.Level);
                stage.Root.EnableInClassList("next", level == wagon.Level + 1);
                stage.Root.EnableInClassList("later", level > wagon.Level + 1);
            }
            bool more = UI.Session.HasUpgrade(wagon, out WagonUpgrade upgrade);
            _upgrade.text = more ? T("{0}: {1} gold", JobOf(wagon.Kind, wagon.Level + 1), upgrade.Price) : T("Fully upgraded");
            _upgrade.SetEnabled(more && UI.Session.Gold >= upgrade.Price);
            _forward.SetEnabled(train.CanMoveForward(_selected));
            _back.SetEnabled(train.CanMoveBack(_selected));
            float speed = train.Balance() * train.Head.Value.SpeedFactor;
            _balance.text = T("Top speed {0}%. Heavy wagons close to the locomotive make the train faster.", (speed * 100f).ToString("F0"));
        }

        private void ShowShop(TrainChain train)
        {
            _shop.Clear();
            _shop.Add(Ui.Text(T("Your train: {0} of {1} wagons", train.Wagons.Count - 1, TrainChain.MaxWagons - 1), "wagon-name"));
            _shop.Add(Ui.Text(T("A new wagon goes behind the one you picked above."), "note"));
            AddOffer(WagonKind.Cargo, T("Carries one kind of good."));
            AddOffer(WagonKind.Passenger, T("Seats {0}. They pay on arrival.", UI.Session.SpecOf(WagonKind.Passenger).Capacity));
            AddOffer(WagonKind.Armored, T("Riders need longer to cut the couplings next to it."));
        }

        private VisualElement MakeCar(DLNode<Wagon> node)
        {
            Wagon wagon = node.Value;
            Button car = Ui.Button("", () => { _selected = node; Refresh(); }, "car");
            car.EnableInClassList("selected", node == _selected);
            car.tooltip = NameOf(wagon.Kind);
            VisualElement picture = Ui.Box("car-picture"), dots = Ui.Box("car-levels");
            picture.style.backgroundImage = UI.Director.Definition.WagonOf(wagon.Kind).PictureOf(wagon.Level);
            for (int i = 1; i <= Levels; i++)
            {
                VisualElement dot = Ui.Box("car-dot");
                dot.EnableInClassList("done", i <= wagon.Level);
                dots.Add(dot);
            }
            car.Add(picture);
            car.Add(dots);
            return car;
        }

        private void AddOffer(WagonKind kind, string use)
        {
            int price = UI.Session.SpecOf(kind).Price;
            Button buy = Ui.Button(T("Buy for {0}", price), () => Change(UI.Session.TryBuyWagon(kind, _selected)));
            buy.SetEnabled(UI.Session.Gold >= price && !UI.Session.Train.IsFull);
            VisualElement picture = Ui.Box("offer-picture");
            picture.style.backgroundImage = UI.Director.Definition.WagonOf(kind).PictureOf(1);
            _shop.Add(Ui.Box("task", picture, Ui.Box("grow", Ui.Text(NameOf(kind), "strong"), Ui.Text(use, "small")), buy));
        }

        private void Change(bool changed)
        {
            if (changed) UI.Director.NotifyChanged();
        }

        private static string LoadOf(Wagon wagon)
        {
            string mass = wagon.Mass.ToString("F0") + " t";
            if (wagon.Kind == WagonKind.Passenger) return T("{0}/{1} seats", wagon.Passengers, wagon.Capacity) + ", " + mass;
            if (wagon.Kind != WagonKind.Cargo) return mass;
            if (wagon.Units == 0) return T("empty") + ", " + mass;
            string load = wagon.Units + " " + wagon.Cargo.Name + ", ";
            if (wagon.SecondUnits > 0) load += wagon.SecondUnits + " " + wagon.SecondCargo.Name + ", ";
            return load + mass;
        }

        /// <summary>What a level gives, with the numbers of the data.</summary>
        private static string WhatOf(WagonDefinition definition, int level)
        {
            WagonUpgrade up = level == 1 ? default : definition.Upgrades[level - 2];
            switch (definition.Kind)
            {
                case WagonKind.Locomotive:
                    return level == 1 ? T("Usual speed") : level == 2 ? T("{0}% faster", ((up.SpeedFactor - 1f) * 100f).ToString("F0"))
                        : T("Turns back {0} seconds", up.RewindSeconds);
                case WagonKind.Passenger:
                    return level == 3 ? T("VIPs pay {0} times", up.VipFare) : T("{0} seats", level == 1 ? definition.ToSpec().Capacity : up.Capacity);
                case WagonKind.Armored:
                    return T("Resists {0} seconds", level == 1 ? Wagon.CutSecondsArmored : up.CutSeconds);
                default:
                    return level == 1 ? T("One good, room for {0}", definition.ToSpec().Capacity) : level == 2 ? T("Two goods in one wagon")
                        : T("Room for {0}", up.Capacity);
            }
        }

        private static string JobOf(WagonKind kind, int level)
        {
            switch (kind)
            {
                case WagonKind.Locomotive: return level == 2 ? T("Fit big cylinders") : T("Fit the clock");
                case WagonKind.Passenger: return level == 2 ? T("Fit the luggage rack") : T("Fit the parlour roof");
                case WagonKind.Armored: return level == 2 ? T("Fit side plates") : T("Fit roof armor");
                default: return level == 2 ? T("Fit the divider") : T("Raise the sides");
            }
        }

        private static string NameOf(WagonKind kind)
        {
            switch (kind)
            {
                case WagonKind.Locomotive: return T("Engine");
                case WagonKind.Passenger: return T("Passenger wagon");
                case WagonKind.Armored: return T("Armored wagon");
                default: return T("Cargo wagon");
            }
        }
    }
}
