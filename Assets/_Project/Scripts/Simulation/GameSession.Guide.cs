using System;

namespace IronCaravan.Simulation
{
    /// <summary>The first things a player has to learn. Saved as bits, so only add at the end.</summary>
    public enum GuideStep { None, Board, Sell, Buy, Depart, Drive, Brake, Load, Shoot }

    /// <summary>
    /// Knows the one thing a new player should do next. A step that was done once never comes back.
    /// </summary>
    public sealed partial class GameSession
    {
        private const float DrivenEnough = 6f; // metres

        private int _learned;
        private bool _boughtHere; // goods bought in this city are not meant to be sold in it

        public bool HasLearned(GuideStep step) => (_learned & 1 << (int)step) != 0;

        private void Learn(GuideStep step) => _learned |= 1 << (int)step;

        /// <summary>At most one step at a time. O(wagons), no allocation.</summary>
        public GuideStep NextStep()
        {
            if (Defeat != Defeat.None) return GuideStep.None;
            return Journey == null ? NextAtStation() : NextOnTheWay();
        }

        private GuideStep NextAtStation()
        {
            bool seat = false, cargo = false;
            for (var n = Train.Head; n != null; n = n.Next)
            {
                seat |= n.Value.HasFreeSeat;
                cargo |= n.Value.Units > 0;
            }
            if (!HasLearned(GuideStep.Board) && seat && Platform.Waiting + Vips.Waiting > 0) return GuideStep.Board;
            if (!HasLearned(GuideStep.Sell) && cargo && !_boughtHere) return GuideStep.Sell;
            if (!HasLearned(GuideStep.Buy) && GuideGood() != null) return GuideStep.Buy;
            return HasLearned(GuideStep.Depart) ? GuideStep.None : GuideStep.Depart;
        }

        /// <summary>
        /// The good that earns most in a city next to this one, or null. Counts what one click would buy.
        /// O(lines x goods x wagons), no allocation.
        /// </summary>
        public Good GuideGood()
        {
            Good best = null;
            int most = 0;
            foreach (RailLine line in Graph.LinesAt(Station))
            {
                if (!line.IsOpen) continue;
                foreach (Good good in _setup.Goods)
                {
                    int profit = PriceAt(line.OtherEnd(Station), good.Id) - PriceAt(Station, good.Id);
                    if (profit <= 0 || (profit *= CratesFor(good, Gold)) <= most) continue;
                    most = profit;
                    best = good;
                }
            }
            return best;
        }

        private GuideStep NextOnTheWay()
        {
            // This has a sign of its own, and only one thing should call at a time
            if (Journey.IsRewinding || Journey.Chain.IsBroken) return GuideStep.None;
            if (!HasLearned(GuideStep.Shoot) && Journey.Raid.HasRiders) return GuideStep.Shoot;
            if (!HasLearned(GuideStep.Drive)) return GuideStep.Drive;
            if (Dock.State == DockState.Away || GuideProduct() < 0) return GuideStep.None;
            if (Dock.State < DockState.Ready) return HasLearned(GuideStep.Brake) ? GuideStep.None : GuideStep.Brake;
            return HasLearned(GuideStep.Load) ? GuideStep.None : GuideStep.Load;
        }

        /// <summary>The first product of the stop that can be loaded now, or -1. O(products * wagons).</summary>
        public int GuideProduct()
        {
            for (int i = 0; Dock.Stop != null && i < Dock.Stop.ProductCount; i++)
            {
                Good good = Dock.Stop.Product(i);
                if (Dock.Stop.Waiting(i) > 0 && Gold >= Dock.Stop.LoadPrice(good) && Dock.RoomFor(good) > 0) return i;
            }
            return -1;
        }

        private void WatchTheDriver()
        {
            if (Train.Head.Value.Distance > DrivenEnough) Learn(GuideStep.Drive);
            if (Dock.State >= DockState.Ready) Learn(GuideStep.Brake);
            if (Dock.State == DockState.Loading) Learn(GuideStep.Load);
            if (Journey.Raid.Hits > 0) Learn(GuideStep.Shoot);
        }
    }
}
