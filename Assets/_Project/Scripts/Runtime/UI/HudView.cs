using System;
using IronCaravan.Simulation;
using UnityEngine.UIElements;
using static IronCaravan.Simulation.Phrases;

namespace IronCaravan.Runtime
{
    /// <summary>
    /// Gold, the goal, the ticket of the trip and the one hint that matters right now. Runs every
    /// frame, so text is only rebuilt when its value changes.
    /// </summary>
    public sealed class HudView
    {
        private enum Hint { None, Start, Riders, Broken, NoCharge, Rewinding, Storm }

        private readonly GameSession _session;
        private readonly VisualElement _layer = Ui.Box("hud"), _pips = Ui.Box("pips"), _robbed, _news, _purse;
        private readonly Label _gold = Ui.Text("", "gold"), _gain = Ui.Text("", "gain"), _goal = Ui.Text("", "goal");
        private readonly Label _robberies = Ui.Text(""), _telegraph = Ui.Text(""), _hint = Ui.Text("", "hint");
        private readonly TripTicket _ticket = new TripTicket();
        private readonly DockPanel _dock;
        private readonly IVisualElementScheduledItem _gainEnd, _purseEnd;
        private int _shownGold, _targetGold;
        private bool _ticketVisible = true, _layerVisible = true;
        private Hint _shownHint = Hint.Start;

        public HudView(GameDirector director, VisualElement root, Action openMenu)
        {
            _session = director.Session;
            _shownGold = _targetGold = _session.Gold;
            _gold.text = _shownGold.ToString();
            _layer.pickingMode = PickingMode.Ignore;
            for (int i = 0; i < _session.Graph.StationCount; i++) _pips.Add(Ui.Box("pip"));

            _purse = Ui.Sign("purse", Ui.Box("coin"), _gold);
            Button menu = Ui.Button(T("Menu"), openMenu, "menu");
            menu.focusable = false; // a focused button would also react to Space, which is the brake
            _layer.Add(Ui.Box("top-left", _purse, _gain, menu));
            _gainEnd = _gain.schedule.Execute(() => _gain.RemoveFromClassList("flash"));
            _purseEnd = _purse.schedule.Execute(() => _purse.RemoveFromClassList("flash"));
            _robbed = Ui.Sign("robbed", _robberies);
            _news = Ui.Sign("news", _telegraph);
            _layer.Add(Ui.Box("top-right", Ui.Sign("goal-sign", _goal, _pips), _robbed, _news));
            VisualElement row = Ui.Box("hint-row", _hint); // centres the sign however long its text is
            row.pickingMode = PickingMode.Ignore;
            _layer.Add(row);
            _layer.Add(_ticket);
            _layer.Add((_dock = new DockPanel(director)).Root);
            root.Add(_layer);

            ShowTelegraph(_session.Telegraph.Current);
            _session.Telegraph.Shown += ShowTelegraph;
        }

        public VisualElement DockRow(int product) => _dock.Row(product);

        public void Dispose()
        {
            _session.Telegraph.Shown -= ShowTelegraph;
        }

        /// <summary>The start and pause menus stand alone in front of the world.</summary>
        public void SetVisible(bool visible)
        {
            if (visible == _layerVisible) return;
            _layerVisible = visible;
            _layer.Show(visible);
        }

        public void RefreshStatus()
        {
            Journey j = _session.Journey;
            // At a station its own sign stands on the right. On the way the goal has the corner.
            _layer.EnableInClassList("driving", j != null);
            _goal.text = _session.IsWon ? T("All cities connected") : _session.OnlyCanyonLeft ? T("Lay the canyon line") : T("Connect all cities");
            _robberies.text = T("Robbed {0} of {1}", _session.Robberies, _session.MaxRobberies);
            _robbed.Show(_session.Robberies > 0);
            for (int i = 0; i < _pips.childCount; i++) _pips[i].EnableInClassList("done", i < _session.ConnectedCities);
        }

        /// <summary>No allocation while nothing changes.</summary>
        public void RefreshDrive()
        {
            Journey j = _session.Journey;
            if (_ticketVisible != (j != null))
            {
                _ticketVisible = j != null;
                _ticket.Show(_ticketVisible);
                if (j != null)
                    _ticket.Begin(_session.StationName(j.Line.OtherEnd(j.Destination)), _session.StationName(j.Destination),
                        _session.Dock.Stop?.Name, _session.Dock.Distance / j.Line.Length);
            }
            RefreshGold();
            _dock.Refresh();

            Hint hint = j == null ? Hint.None : FindHint(j);
            if (hint != _shownHint)
            {
                _shownHint = hint;
                _hint.Show(hint != Hint.None);
                _hint.text = Describe(hint);
                _hint.EnableInClassList("danger", hint == Hint.Riders || hint == Hint.Broken || hint == Hint.NoCharge);
            }
            if (j != null)
                _ticket.Refresh(j.Progress, j.Line.Length, (int)(j.Motor.Speed * 3.6f), j.Compass.Charge, j.IsRewinding);
        }

        /// <summary>The number runs to its new value, so the player sees that it changed and which way.</summary>
        private void RefreshGold()
        {
            int gold = _session.Gold;
            if (gold != _targetGold)
            {
                int change = gold - _targetGold;
                _targetGold = gold;
                _gain.text = (change > 0 ? "+" : "") + change;
                _gain.EnableInClassList("loss", change < 0);
                Flash(_gain, _gainEnd, 900);
                Flash(_purse, _purseEnd, 120);
            }
            if (_shownGold == gold) return;
            int left = gold - _shownGold;
            _shownGold += SettingsScreen.ReducedMotion || Math.Abs(left) < 8 ? left : left / 8;
            _gold.text = _shownGold.ToString();
        }

        /// <summary>A second flash moves the end of the first one instead of being cut short by it.</summary>
        private static void Flash(VisualElement element, IVisualElementScheduledItem end, long milliseconds)
        {
            element.AddToClassList("flash");
            end.ExecuteLater(milliseconds);
        }

        private Hint FindHint(Journey j)
        {
            if (j.IsRewinding) return Hint.Rewinding;
            if (j.Chain.IsBroken) return j.Compass.Charge > 0f ? Hint.Broken : Hint.NoCharge;
            for (int i = 0; i < BanditRaid.MaxBandits; i++)
            {
                BanditState state = j.Raid[i].State;
                if (state == BanditState.Chasing || state == BanditState.Cutting) return Hint.Riders;
            }
            if (j.Chain.Head.Value.Distance < 3f) return _session.HasLearned(GuideStep.Drive) ? Hint.Start : Hint.None; // the arrow says it
            return _session.Weather.IsStormy(j.Line.Id) ? Hint.Storm : Hint.None;
        }

        private static string Describe(Hint hint)
        {
            switch (hint)
            {
                case Hint.Start: return T("Hold W to drive, Space to brake");
                case Hint.Riders: return T("Riders! Click them");
                case Hint.Broken: return T("Wagons cut off! Hold R");
                case Hint.NoCharge: return T("Wagons cut off! Back up with S");
                case Hint.Rewinding: return T("Turning back time");
                case Hint.Storm: return T("Salt storm, half speed");
                default: return "";
            }
        }

        private void ShowTelegraph(string message)
        {
            _telegraph.text = message;
            _news.Show(message != "");
        }
    }
}
