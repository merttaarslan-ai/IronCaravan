using System;
using IronCaravan.Simulation;
using UnityEngine;
using UnityEngine.UIElements;
using static IronCaravan.Simulation.Phrases;

namespace IronCaravan.Runtime
{
    /// <summary>Market phase: what is on board, and a price table that can be sorted.</summary>
    public sealed class MarketScreen : UIScreen
    {
        private readonly VisualElement _load = Ui.Box("wagons"), _header = Ui.Box("goods-row"), _rows = Ui.Box("goods");
        private readonly Button _sell, _fill, _back;
        private Button _asked; // buys the good the arrow points at

        public MarketScreen(GameUI ui) : base(ui, T("Market"), true)
        {
            Root.AddToClassList("wide-board");
            _sell = Ui.Button("", () => { UI.Session.SellAll(); UI.Director.NotifyChanged(); }, "primary");
            _fill = Ui.Button(T("Fill all for me"), () => { UI.Session.AutoLoad(); UI.Director.NotifyChanged(); });
            Root.Add(_load);
            Root.Add(Ui.Row(_sell, _fill));
            Root.Add(Ui.Text(T("For sale: buy where it is cheap, sell where it is dear"), "heading"));
            _header.AddToClassList("goods-header");
            Root.Add(_header);
            Root.Add(_rows);
            Root.Add(_back = Ui.Button(T("Back"), UI.Back, "quiet"));
        }

        public override Button GuideTarget(GuideStep step) =>
            step == GuideStep.Sell ? _sell : step == GuideStep.Buy ? _asked : _back;

        public override void Refresh()
        {
            MarketBoard market = UI.Session.Market;
            CargoManifest load = UI.Session.Manifest;
            int empty = 0, worth = 0;
            bool canBuy = false;
            for (var n = UI.Session.Train.Head; n != null; n = n.Next)
                if (n.Value.IsEmptyCargo) empty++;
            _load.Clear();
            for (int i = 0; i < load.Count; i++)
            {
                int value = load[i].Units * market.PriceOf(load[i].Good);
                worth += value;
                VisualElement chip = Ui.Box("chip", Ui.Swatch(ColorOf(load[i].Good)), Ui.Text(load[i].Units + " " + load[i].Good.Name));
                chip.tooltip = T("worth {0}", value);
                _load.Add(chip);
            }
            if (empty > 0 || load.Count == 0)
                _load.Add(Ui.Box("chip", Ui.Text(empty == 0 ? T("No cargo wagon") : empty == 1 ? T("1 empty wagon") : T("{0} empty wagons", empty))));
            _sell.text = worth == 0 ? T("Nothing to sell") : T("Sell all for {0} gold", worth);
            _sell.SetEnabled(worth > 0);

            _header.Clear();
            AddColumn(MarketColumn.Name, T("Good"), "name");
            AddColumn(MarketColumn.Price, T("Price"), "number");
            _header.Add(Ui.Text(T("Change"), "change"));
            AddColumn(MarketColumn.Weight, T("Weight"), "number");
            AddColumn(MarketColumn.Rarity, T("Rarity"), "number");
            _header.Add(Ui.Text("", "buy"));

            Good wanted = UI.Session.WantedAt(UI.Session.Station);
            _rows.Clear();
            _asked = null;
            Good guided = UI.Session.GuideGood();
            for (int i = 0; i < market.Count; i++) 
            {
                canBuy |= UI.Session.CratesFor(market[i].Good, UI.Session.Gold) > 0;
                _rows.Add(MakeRow(market[i], market[i].Good == wanted, market[i].Good == guided));
            }
            _fill.SetEnabled(canBuy);
        }

        private VisualElement MakeRow(MarketRow row, bool wanted, bool guided)
        {
            int percent = Mathf.RoundToInt((row.Price / (float)row.Good.BasePrice - 1f) * 100f);
            string change = percent == 0 ? T("usual") : percent > 0 ? T("{0}% dearer", percent) : T("{0}% cheaper", -percent);
            Label changeLabel = Ui.Text(change, "change");
            changeLabel.AddToClassList(percent < 0 ? "cheap" : percent > 0 ? "dear" : "small");

            int units = UI.Session.CratesFor(row.Good, UI.Session.Gold);
            bool sold = UI.Session.StockOf(row.Good) > 0, hasRoom = UI.Session.Dock.RoomFor(row.Good) > 0;
            Button buy = Ui.Button(!sold ? T("None left") : !hasRoom ? T("Wagons full") : units == 0 ? T("Too dear") : T("Buy {0} for {1}", units, units * row.Price),
                () => { UI.Session.Buy(row.Good); UI.Director.NotifyChanged(); }, "buy");
            buy.SetEnabled(sold && hasRoom && units > 0);
            if (guided) _asked = buy;

            VisualElement name = Ui.Box("name", Ui.Swatch(ColorOf(row.Good)), Ui.Text(row.Good.Name, "strong"));
            if (wanted) name.Add(Ui.Text(T("wanted"), "tag"));
            return Ui.Box("goods-row", name, Ui.Text(row.Price.ToString(), "number"), changeLabel,
                Ui.Text(row.Good.Weight.ToString(), "number"), Ui.Text(row.Good.Rarity.ToString(), "number"), buy);
        }

        private Color ColorOf(Good good) => UI.Director.Definition.Goods[good.Id].CrateMaterial.color;

        private void AddColumn(MarketColumn column, string text, string className)
        {
            MarketBoard market = UI.Session.Market;
            bool active = market.SortedBy == column;
            bool descendingNext = active && !market.Descending;
            Button button = Ui.Button(text, () =>
            {
                UI.Session.Market.SortBy(column, descendingNext);
                Refresh();
            }, className);
            button.AddToClassList("sort");
            button.tooltip = T("Sort by {0}", Lower(text));
            if (active)
            {
                VisualElement arrow = Ui.Box("arrow");
                arrow.EnableInClassList("down", market.Descending);
                button.Add(arrow);
            }
            _header.Add(button);
        }
    }
}
