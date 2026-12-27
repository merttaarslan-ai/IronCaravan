using System;
using IronCaravan.Simulation;
using NUnit.Framework;
using UnityEngine;

namespace IronCaravan.Tests.EditMode
{
    public sealed class UpgradeTests
    {
        private const float Dt = 0.02f;
        private static readonly Good Salt = new Good(0, "Salt", 10, 2, 1), Coal = new Good(1, "Coal", 20, 4, 1);

        private static SessionSetup Setup() => new SessionSetup
        {
            StationNames = new[] { "A", "B", "C" },
            Graph = new RailGraph(3, new[] { new RailLine(0, 0, 1, 400), new RailLine(1, 1, 2, 150) }),
            Goods = new[] { Salt, Coal },
            Freight = new[] { new FreightSpec { Name = "Mine", Line = 0, At = 0.5f, Products = new[] { Salt }, Wanted = Coal } },
            Locomotive = new WagonSpec { Kind = WagonKind.Locomotive, Mass = 30, Upgrades = new[]
                { new WagonUpgrade { Price = 200, SpeedFactor = 1.2f }, new WagonUpgrade { Price = 400, RewindSeconds = 15f } } },
            Cargo = new WagonSpec { Kind = WagonKind.Cargo, Mass = 12, Capacity = 20, Price = 100, Upgrades = new[]
                { new WagonUpgrade { Price = 200, TwoHolds = true }, new WagonUpgrade { Price = 400, Capacity = 30 } } },
            Armored = new WagonSpec { Kind = WagonKind.Armored, Mass = 22, Price = 140, Upgrades = new[]
                { new WagonUpgrade { Price = 200, CutSeconds = 15f }, new WagonUpgrade { Price = 400, CutSeconds = 20f } } },
            Passenger = new WagonSpec { Kind = WagonKind.Passenger, Mass = 14, Capacity = 6, Price = 120, Upgrades = new[]
                { new WagonUpgrade { Price = 200, Capacity = 8 }, new WagonUpgrade { Price = 400, VipFare = 2 } } },
            StartCargoWagons = 1, StartGold = 5000, MarketStock = 6,
            CanyonLine = 1, CanyonRows = new[] { "S.G" }, CanyonTrackLimit = 1
        };

        private static Wagon Find(GameSession s, WagonKind kind)
        {
            for (var n = s.Train.Head; n != null; n = n.Next)
                if (n.Value.Kind == kind) return n.Value;
            return null;
        }

        [Test]
        public void AnUpgrade_CostsItsPrice_AndStopsAtTheTop()
        {
            var s = new GameSession(Setup());
            Wagon cargo = Find(s, WagonKind.Cargo);
            Assert.That(s.TryUpgrade(cargo), Is.True);
            Assert.That(s.TryUpgrade(cargo), Is.True);
            Assert.That(s.Gold, Is.EqualTo(5000 - 600));
            Assert.That(cargo.Level, Is.EqualTo(3));
            Assert.That(cargo.Capacity, Is.EqualTo(30));
            Assert.That(cargo.HasTwoHolds, Is.True, "level 3 keeps what level 2 gave");
            Assert.That(s.TryUpgrade(cargo), Is.False);
            Assert.That(s.Gold, Is.EqualTo(4400));
        }

        [Test]
        public void WithoutTheGold_OrOnTheWay_NothingHappens()
        {
            SessionSetup poor = Setup();
            poor.StartGold = 199;
            var s = new GameSession(poor);
            Assert.That(s.TryUpgrade(s.Train.Head.Value), Is.False);
            Assert.That(s.Gold, Is.EqualTo(199));

            s = new GameSession(Setup());
            s.Depart(s.Graph.Line(0));
            Assert.That(s.TryUpgrade(s.Train.Head.Value), Is.False);
        }

        [Test]
        public void ADivider_LetsTwoGoodsShareTheRoom_ButNotThree()
        {
            var wagon = new Wagon(1, WagonKind.Cargo, 12, 20);
            var tea = new Good(2, "Tea", 5, 1, 1);
            wagon.Load(Salt, 4);
            Assert.That(wagon.RoomFor(Coal), Is.Zero);
            wagon.Upgrade(new WagonUpgrade { TwoHolds = true });
            Assert.That(wagon.RoomFor(Coal), Is.EqualTo(3), "20 - 4 x 2 = 12, a crate of coal weighs 4");
            wagon.Load(Coal, 2);
            Assert.That(wagon.RoomFor(tea), Is.Zero);
            Assert.That(wagon.RoomFor(Salt), Is.EqualTo(2));
            Assert.That(wagon.Mass, Is.EqualTo(12 + 16));
        }

        [Test]
        public void WhenTheFirstHoldRunsEmpty_TheSecondMovesUp()
        {
            var wagon = new Wagon(1, WagonKind.Cargo, 12, 20);
            wagon.Upgrade(new WagonUpgrade { TwoHolds = true });
            wagon.Load(Salt, 2);
            wagon.Load(Coal, 3);
            Assert.That(wagon.Take(Salt, 5), Is.EqualTo(2));
            Assert.That(wagon.Cargo, Is.SameAs(Coal));
            Assert.That(wagon.Units, Is.EqualTo(3));
            Assert.That(wagon.SecondUnits, Is.Zero);
            Assert.That(wagon.Take(Coal, 3), Is.EqualTo(3));
            Assert.That(wagon.IsEmptyCargo, Is.True);
        }

        [Test]
        public void TheMarket_FillsBothHolds_AndSellsBoth()
        {
            var s = new GameSession(Setup());
            Wagon cargo = Find(s, WagonKind.Cargo);
            Assert.That(s.Buy(Salt), Is.EqualTo(6));
            Assert.That(s.CratesFor(Coal, s.Gold), Is.Zero, "one good without the divider");
            s.TryUpgrade(cargo);
            Assert.That(s.Buy(Coal), Is.EqualTo(2), "20 - 12 = 8");
            Assert.That(s.Manifest.Count, Is.EqualTo(2));
            int worth = 6 * s.Market.PriceOf(Salt) + 2 * s.Market.PriceOf(Coal);
            Assert.That(s.SellAll(), Is.EqualTo(worth));
            Assert.That(cargo.IsEmptyCargo, Is.True);
            Assert.That(s.StockOf(Coal), Is.EqualTo(6));
        }

        [Test]
        public void AFullShelf_GoesToTheWagonThatTakesMost()
        {
            var s = new GameSession(Setup());
            s.TryBuyWagon(WagonKind.Cargo, s.Train.Head);
            s.TryUpgrade(s.Train.Head.Next.Value);
            s.Buy(Salt); // 12 of 20 in one of them
            Assert.That(s.Buy(Coal), Is.EqualTo(5), "the empty wagon takes five, the other hold two");
        }

        [Test]
        public void AVip_GetsTheBestSeat_AndPaysTwice()
        {
            var s = new GameSession(Setup());
            s.TryBuyWagon(WagonKind.Passenger, s.Train.Wagons.Tail);
            Wagon plain = Find(s, WagonKind.Passenger), fine = s.Train.Wagons.Tail.Value;
            s.TryUpgrade(fine);
            Assert.That(fine.Capacity, Is.EqualTo(8));
            s.TryUpgrade(fine);
            s.Vips.Arrive(new Passenger(900, "Judge Test", 70, 0f, true), 1);
            int fares = 0;
            for (int i = 0; i < 10 && s.TryBoard(out Passenger p); i++)
            {
                fares += p.IsVip ? 2 * p.Fare : p.Fare;
                if (!p.IsVip) break;
            }
            Assert.That(fine.Fares, Is.GreaterThanOrEqualTo(140));
            Assert.That(plain.Passengers, Is.EqualTo(1), "others leave the best seats free");
            Assert.That(fine.Fares + plain.Fares, Is.EqualTo(fares));
        }

        [Test]
        public void TheEngine_RunsFaster_AndTurnsBackMoreTime()
        {
            float Ride(int upgrades, out float seconds)
            {
                var s = new GameSession(Setup());
                for (int i = 0; i < upgrades; i++) s.TryUpgrade(s.Train.Head.Value);
                s.Depart(s.Graph.Line(0));
                float top = 0f;
                while (!s.Journey.HasArrived) { s.Step(Dt, new DriveInput { Throttle = 1f }); top = Math.Max(top, s.Journey.Motor.Speed); }
                seconds = s.Journey.Compass.Capacity * Dt;
                return top;
            }
            float before = Ride(0, out float ten), after = Ride(2, out float fifteen);
            Assert.That(after, Is.EqualTo(before * 1.2f).Within(0.3f));
            Assert.That(ten, Is.EqualTo(10f).Within(0.01f));
            Assert.That(fifteen, Is.EqualTo(15f).Within(0.01f));
        }

        [Test]
        public void SidePlates_HoldTheRidersLonger()
        {
            float SecondsToCut(params WagonUpgrade[] upgrades)
            {
                var chain = new TrainChain(new Wagon(0, WagonKind.Locomotive, 30f, 0), 5f);
                var armored = new Wagon(1, WagonKind.Armored, 22f, 0);
                foreach (WagonUpgrade u in upgrades) armored.Upgrade(u);
                chain.Insert(chain.Head, armored);
                chain.PlaceHead(50f);
                var raid = new BanditRaid(new System.Random(1));
                raid.AddWave(new BanditWave(10f, 1));
                float cutting = 0f;
                for (int i = 0; i < 5000 && !chain.IsBroken; i++)
                {
                    raid.Step(Dt, chain, 0f);
                    if (raid[0].State == BanditState.Cutting) cutting += Dt;
                }
                return cutting;
            }
            Assert.That(SecondsToCut(), Is.EqualTo(10f).Within(0.1f));
            Assert.That(SecondsToCut(new WagonUpgrade { CutSeconds = 15f }), Is.EqualTo(15f).Within(0.1f));
        }

        [Test]
        public void Upgrades_AndBothHolds_AreSaved()
        {
            var s = new GameSession(Setup());
            Wagon cargo = Find(s, WagonKind.Cargo);
            s.TryUpgrade(s.Train.Head.Value);
            s.TryUpgrade(cargo);
            s.Buy(Salt);
            s.Buy(Coal);
            string text = JsonUtility.ToJson(s.Save());
            SavedGame saved = JsonUtility.FromJson<SavedGame>(text);
            Assert.That(GameSession.Fits(Setup(), saved), Is.True);
            var after = new GameSession(Setup(), saved);
            Assert.That(after.Train.Head.Value.Level, Is.EqualTo(2));
            Assert.That(after.Train.Head.Value.SpeedFactor, Is.EqualTo(1.2f));
            Wagon same = Find(after, WagonKind.Cargo);
            Assert.That(same.Level, Is.EqualTo(2));
            Assert.That(same.UnitsOf(Salt), Is.EqualTo(6));
            Assert.That(same.UnitsOf(Coal), Is.EqualTo(2));
        }

        [Test]
        public void AnOlderSave_HasPlainWagons()
        {
            var s = new GameSession(Setup());
            s.Buy(Salt);
            string old = System.Text.RegularExpressions.Regex.Replace(JsonUtility.ToJson(s.Save()),
                @",""(Level|SecondGood|SecondUnits|EngineLevel)"":-?\d+", "");
            Assert.That(old, Does.Not.Contain("Level"));
            var after = new GameSession(Setup(), JsonUtility.FromJson<SavedGame>(old));
            Wagon cargo = Find(after, WagonKind.Cargo);
            Assert.That(after.Train.Head.Value.Level, Is.EqualTo(1));
            Assert.That(cargo.Level, Is.EqualTo(1));
            Assert.That(cargo.UnitsOf(Salt), Is.EqualTo(6));
            Assert.That(cargo.SecondUnits, Is.Zero);
        }
    }
}
