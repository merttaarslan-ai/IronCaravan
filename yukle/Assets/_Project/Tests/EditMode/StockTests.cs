using System.Text.RegularExpressions;
using IronCaravan.Simulation;
using NUnit.Framework;
using UnityEngine;

namespace IronCaravan.Tests.EditMode
{
    public sealed class StockTests
    {
        private static readonly Good Salt = new Good(0, "Salt", 10, 2, 1), Coal = new Good(1, "Coal", 20, 4, 1);

        private static SessionSetup Setup() => new SessionSetup
        {
            StationNames = new[] { "A", "B", "C" },
            Graph = new RailGraph(3, new[] { new RailLine(0, 0, 1, 150), new RailLine(1, 1, 2, 150) }),
            Goods = new[] { Salt, Coal },
            Freight = new[] { new FreightSpec { Name = "Mine", Line = 0, At = 0.5f, Products = new[] { Salt }, Wanted = Coal } },
            Locomotive = new WagonSpec { Kind = WagonKind.Locomotive, Mass = 30 },
            Cargo = new WagonSpec { Kind = WagonKind.Cargo, Mass = 12, Capacity = 20, Price = 100 },
            Armored = new WagonSpec { Kind = WagonKind.Armored, Mass = 25, Price = 150 },
            Passenger = new WagonSpec { Kind = WagonKind.Passenger, Mass = 14, Capacity = 3, Price = 120 },
            StartCargoWagons = 4, StartGold = 1000, MarketStock = 6,
            CanyonLine = 1, CanyonRows = new[] { "S.G" }, CanyonTrackLimit = 1
        };

        private static void Ride(GameSession s)
        {
            s.Depart(s.Graph.Line(0));
            for (int i = 0; i < 20000 && !s.Journey.HasArrived; i++) s.Step(0.02f, new DriveInput { Throttle = 1f });
            s.Arrive();
        }

        [Test]
        public void ACitySellsOnlyWhatItHas_AndHasNewGoodsAfterATrip()
        {
            var s = new GameSession(Setup());
            Assert.That(s.Buy(Salt), Is.EqualTo(6), "a wagon would take ten");
            Assert.That(s.Buy(Salt), Is.Zero);
            Assert.That(s.StockOf(Coal), Is.EqualTo(6), "every good has its own shelf");
            Ride(s);
            Assert.That(s.StockOf(Salt), Is.EqualTo(6));
            Ride(s);
            Assert.That(s.StockOf(Salt), Is.EqualTo(6));
        }

        [Test]
        public void SellingAgain_FillsTheShelf_ButNeverBeyondItsSize()
        {
            var s = new GameSession(Setup());
            int gold = s.Gold;
            s.Buy(Salt);
            s.SellAll();
            Assert.That(s.StockOf(Salt), Is.EqualTo(6));
            Assert.That(s.Gold, Is.EqualTo(gold));
            s.Buy(Salt);
            Ride(s);
            s.SellAll();
            Assert.That(s.StockOf(Salt), Is.EqualTo(6));
        }

        [Test]
        public void TheStock_IsSaved_AndAnOldSaveStartsFull()
        {
            var s = new GameSession(Setup());
            s.Buy(Salt);
            string text = JsonUtility.ToJson(s.Save());
            Assert.That(new GameSession(Setup(), JsonUtility.FromJson<SavedGame>(text)).StockOf(Salt), Is.Zero);
            string old = Regex.Replace(text, @",""Stock"":\[[^\]]*\]", "");
            Assert.That(old, Does.Not.Contain("Stock\""));
            Assert.That(new GameSession(Setup(), JsonUtility.FromJson<SavedGame>(old)).StockOf(Salt), Is.EqualTo(6));
        }
    }
}
