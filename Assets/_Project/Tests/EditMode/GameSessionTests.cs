using IronCaravan.Simulation;
using NUnit.Framework;

namespace IronCaravan.Tests.EditMode
{
    public sealed class GameSessionTests
    {
        private static GameSession Make() => new GameSession(new SessionSetup
        {
            StationNames = new[] { "A", "B", "C" },
            Graph = new RailGraph(3, new[] { new RailLine(0, 0, 1, 150), new RailLine(1, 1, 2, 150) }),
            Goods = new[] { new Good(0, "Salt", 10, 2, 1), new Good(1, "Silk", 60, 1, 3) },
            Locomotive = new WagonSpec { Kind = WagonKind.Locomotive, Mass = 30 },
            Cargo = new WagonSpec { Kind = WagonKind.Cargo, Mass = 12, Capacity = 20, Price = 100 },
            Armored = new WagonSpec { Kind = WagonKind.Armored, Mass = 25, Price = 150 },
            Passenger = new WagonSpec { Kind = WagonKind.Passenger, Mass = 14, Capacity = 3, Price = 120 },
            CanyonLine = 1, CanyonRows = new[] { "S.G" }, CanyonTrackLimit = 1
        });

        private static void Ride(GameSession s, int destination)
        {
            s.Depart(s.NextLineTo(destination));
            for (int i = 0; i < 20000 && !s.Journey.HasArrived; i++)
            {
                s.Step(0.02f, new DriveInput { Throttle = 1f });
                for (int b = 0; b < BanditRaid.MaxBandits; b++) s.Journey.Raid.Hit(b);
            }
            s.Arrive();
        }

        [Test]
        public void FullLoop_BoardBuyRideSellSolveCanyon_WinsTheGame()
        {
            var s = Make();
            int boarded = 0;
            while (s.TryBoard(out _)) boarded++;
            Assert.That(boarded, Is.EqualTo(3), "three seats");

            int gold = s.Gold;
            int units = s.Buy(s.Market[0].Good);
            Assert.That(units, Is.GreaterThan(0));
            Assert.That(s.Gold, Is.LessThan(gold).And.GreaterThanOrEqualTo(0));
            Assert.That(s.Buy(s.Market[0].Good), Is.Zero, "no empty wagon left");
            Assert.That(s.Manifest.Count, Is.EqualTo(1));

            int beforeRide = s.Gold;
            Ride(s, 1);
            Assert.That(s.Station, Is.EqualTo(1));
            Assert.That(s.Gold, Is.GreaterThan(beforeRide), "fares were paid");
            Assert.That(s.SellAll(), Is.GreaterThan(0));
            Assert.That(s.SellAll(), Is.Zero);

            Assert.That(s.NextLineTo(2), Is.Null, "canyon is closed");
            Assert.That(s.TryOpenCanyon(), Is.False);
            s.Canyon.Toggle(1);
            Assert.That(s.TryOpenCanyon(), Is.True);
            Ride(s, 2);
            Assert.That(s.IsWon, Is.True);
        }

        [Test]
        public void BuyWagon_NeedsGold()
        {
            var s = Make();
            Assert.That(s.TryBuyWagon(WagonKind.Armored, s.Train.Head), Is.True);
            Assert.That(s.Train.Head.Next.Value.Kind, Is.EqualTo(WagonKind.Armored));
            Assert.That(s.Gold, Is.EqualTo(150));
            Assert.That(s.TryBuyWagon(WagonKind.Armored, s.Train.Head), Is.True);
            Assert.That(s.TryBuyWagon(WagonKind.Cargo, s.Train.Head), Is.False);
        }

        [Test]
        public void WagonsLeftOnTheLine_AreLost()
        {
            var s = Make();
            s.Depart(s.Graph.Line(0));
            s.Train.CutBefore(s.Train.Head.Next, 0f);
            while (!s.Journey.HasArrived) s.Step(0.02f, new DriveInput { Throttle = 1f });
            Assert.That(s.Arrive().LostWagons, Is.EqualTo(2));
            Assert.That(s.Train.Wagons.Count, Is.EqualTo(1));
        }

        private static void RideAndGetRobbed(GameSession s, int cutBehind)
        {
            s.Depart(s.Graph.Line(0));
            var node = s.Train.Head;
            for (int i = 0; i < cutBehind; i++) node = node.Next;
            s.Train.CutBefore(node.Next, 0f);
            while (!s.Journey.HasArrived) s.Step(0.02f, new DriveInput { Throttle = 1f });
            s.Arrive();
        }

        [Test]
        public void NoWagonsAndNoGold_IsBankruptcy()
        {
            var s = Make();
            s.TryBuyWagon(WagonKind.Armored, s.Train.Head);
            s.TryBuyWagon(WagonKind.Armored, s.Train.Head);
            RideAndGetRobbed(s, 0);
            Assert.That(s.Defeat, Is.EqualTo(Defeat.Bankrupt));
            float clock = s.Clock;
            s.Step(0.02f, default);
            Assert.That(s.Clock, Is.EqualTo(clock), "the world stands still");
            Assert.That(() => s.Depart(s.Graph.Line(0)), Throws.InvalidOperationException);
        }

        [Test]
        public void NoWagons_ButGoldForOne_IsNotTheEnd()
        {
            var s = Make();
            RideAndGetRobbed(s, 0);
            Assert.That(s.Robberies, Is.EqualTo(1));
            Assert.That(s.Defeat, Is.EqualTo(Defeat.None));
            Assert.That(s.TryBuyWagon(WagonKind.Cargo, s.Train.Head), Is.True);
        }

        [Test]
        public void TheThirdRobbery_LosesTheGame()
        {
            var s = Make();
            s.TryBuyWagon(WagonKind.Armored, s.Train.Head);
            s.TryBuyWagon(WagonKind.Armored, s.Train.Head);
            for (int i = 1; i <= 3; i++)
            {
                Assert.That(s.Defeat, Is.EqualTo(Defeat.None));
                RideAndGetRobbed(s, s.Train.Wagons.Count - 2); // only the last wagon
                Assert.That(s.Robberies, Is.EqualTo(i));
            }
            Assert.That(s.Defeat, Is.EqualTo(Defeat.Robbed));
        }

        [Test]
        public void WagonsWonBackInTime_AreNoRobbery()
        {
            var s = Make();
            s.Depart(s.Graph.Line(0));
            for (int i = 0; i < 100; i++) s.Step(0.02f, new DriveInput { Throttle = 1f });
            s.Train.CutBefore(s.Train.Wagons.Tail, 0f);
            for (int i = 0; i < 50; i++) s.Step(0.02f, new DriveInput { Throttle = 1f });
            for (int i = 0; i < 30; i++) s.Step(0.02f, new DriveInput { Rewind = true });
            Assert.That(s.Train.IsBroken, Is.False);
            while (!s.Journey.HasArrived) s.Step(0.02f, new DriveInput { Throttle = 1f });
            s.Arrive();
            Assert.That(s.Robberies, Is.Zero);
        }

        [Test]
        public void AWonGame_CannotBeLost()
        {
            var s = Make();
            s.Canyon.Toggle(1);
            s.TryOpenCanyon();
            Ride(s, 1);
            Ride(s, 2);
            Assert.That(s.IsWon, Is.True);
            s.TryBuyWagon(WagonKind.Armored, s.Train.Head);
            s.Depart(s.Graph.Line(1));
            s.Train.CutBefore(s.Train.Head.Next, 0f);
            while (!s.Journey.HasArrived) s.Step(0.02f, new DriveInput { Throttle = 1f });
            s.Arrive();
            Assert.That(s.Defeat, Is.EqualTo(Defeat.None));
        }

        [Test]
        public void Riders_LeaveTheTrainAloneAtTheStopAndBeforeTheCity()
        {
            var ore = new Good(0, "Iron ore", 20, 3, 1);
            var s = new GameSession(new SessionSetup
            {
                StationNames = new[] { "A", "B" },
                Graph = new RailGraph(2, new[] { new RailLine(0, 0, 1, 342f), new RailLine(1, 0, 1, 900) }),
                Goods = new[] { ore },
                Freight = new[] { new FreightSpec { Line = 0, At = 0.5f, Products = new[] { ore }, SecondsPerCrate = 5f } },
                Locomotive = new WagonSpec { Kind = WagonKind.Locomotive, Mass = 30 },
                Cargo = new WagonSpec { Kind = WagonKind.Cargo, Mass = 12, Capacity = 20, Price = 100 },
                Passenger = new WagonSpec { Kind = WagonKind.Passenger, Mass = 14, Capacity = 3, Price = 120 },
                Waves = new[] { new WaveSpec { At = 0.25f, Riders = 1 }, new WaveSpec { At = 0.45f, Riders = 2 }, new WaveSpec { At = 0.65f, Riders = 2 } },
                StartGold = 100, CanyonLine = 1, CanyonRows = new[] { "S.G" }, CanyonTrackLimit = 1
            });
            s.Depart(s.Graph.Line(0));
            int waves = 0;
            for (int i = 0; i < 6000 && s.Journey != null && !s.Journey.HasArrived; i++)
            {
                float head = s.Train.Head.Value.Distance;
                s.Step(0.02f, new DriveInput { Throttle = 1f });
                if (s.Journey == null || s.Journey.Raid.WavesStarted == waves) continue;
                waves = s.Journey.Raid.WavesStarted;
                Assert.That(System.Math.Abs(head - 171f), Is.GreaterThan(89f));
                Assert.That(head, Is.LessThan(283f));
            }
            Assert.That(waves, Is.EqualTo(3), "all of them still come");
        }

        [Test]
        public void TheNextCity_IsTheNearestOne_AndTheCanyonComesLast()
        {
            var s = new GameSession(new SessionSetup
            {
                StationNames = new[] { "A", "B", "C", "D" },
                Graph = new RailGraph(4, new[] { new RailLine(0, 0, 1, 200f), new RailLine(1, 0, 2, 120f), new RailLine(2, 1, 3, 120f) }),
                Goods = new[] { new Good(0, "Salt", 10, 2, 1) },
                Locomotive = new WagonSpec { Kind = WagonKind.Locomotive, Mass = 30 },
                Cargo = new WagonSpec { Kind = WagonKind.Cargo, Mass = 12, Capacity = 20, Price = 100 },
                Passenger = new WagonSpec { Kind = WagonKind.Passenger, Mass = 14, Capacity = 3, Price = 120 },
                CanyonLine = 2, CanyonRows = new[] { "S.G" }, CanyonTrackLimit = 1
            });
            void Ride(int city)
            {
                while (s.Station != city)
                {
                    s.Depart(s.NextLineTo(city));
                    while (!s.Journey.HasArrived) s.Step(0.02f, new DriveInput { Throttle = 1f });
                    s.Arrive();
                }
            }
            Assert.That(s.NextCity(), Is.EqualTo(2));
            Ride(2);
            Assert.That(s.OnlyCanyonLeft, Is.False);
            Assert.That(s.NextCity(), Is.EqualTo(1));
            Ride(1);
            Assert.That(s.OnlyCanyonLeft, Is.True);
            Assert.That(s.NextCity(), Is.EqualTo(-1), "the track begins here");
            Ride(0);
            Assert.That(s.NextCity(), Is.EqualTo(1));
            Ride(1);
            s.Canyon.Toggle(1);
            Assert.That(s.TryOpenCanyon(), Is.True);
            Assert.That(s.NextCity(), Is.EqualTo(3));
            Ride(3);
            Assert.That(s.IsWon, Is.True);
            Assert.That(s.NextCity(), Is.EqualTo(-1));
        }
    }
}
