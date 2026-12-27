using IronCaravan.Simulation;
using NUnit.Framework;

namespace IronCaravan.Tests.EditMode
{
    public sealed class FreightTests
    {
        private static readonly Good Timber = new Good(0, "Timber", 14, 5, 1), Ore = new Good(1, "Iron ore", 20, 4, 2);

        private static GameSession Make(int gold = 300, int wantedAtB = -1, Good[] products = null) => new GameSession(new SessionSetup
        {
            StationNames = new[] { "A", "B", "C" },
            Graph = new RailGraph(3, new[] { new RailLine(0, 0, 1, 300), new RailLine(1, 1, 2, 150) }),
            Goods = new[] { Timber, Ore },
            StationWants = new[] { -1, wantedAtB, -1 },
            Locomotive = new WagonSpec { Kind = WagonKind.Locomotive, Mass = 30 },
            Cargo = new WagonSpec { Kind = WagonKind.Cargo, Mass = 12, Capacity = 20, Price = 100 },
            Armored = new WagonSpec { Kind = WagonKind.Armored, Mass = 25, Price = 150 },
            Passenger = new WagonSpec { Kind = WagonKind.Passenger, Mass = 14, Capacity = 3, Price = 120 },
            Freight = new[]
            {
                new FreightSpec { Name = "Forest", Line = 0, At = 0.4f, Products = products ?? new[] { Timber }, Wanted = Ore, Capacity = 8 }
            },
            StartGold = gold, CanyonLine = 1, CanyonRows = new[] { "S.G" }, CanyonTrackLimit = 1
        });

        private static void StopAtTheForest(GameSession s)
        {
            s.Depart(s.Graph.Line(0));
            s.Train.PlaceHead(s.Dock.Distance + 5f);
        }

        private static void Hold(GameSession s, float seconds, DriveInput input)
        {
            for (float t = 0f; t < seconds; t += 0.02f) s.Step(0.02f, input);
        }

        [Test]
        public void EveryProduct_HasItsOwnQueue_AndProductionStopsWhenBothAreFull()
        {
            var stop = new FreightStop(new FreightSpec
                { Name = "Mine", Products = new[] { Ore, Timber }, Wanted = Timber, Capacity = 6, SecondsPerCrate = 1f }, new System.Random(1));
            for (int i = 0; i < 1000; i++) stop.Tick(0.1f);
            Assert.That(stop.Waiting(0), Is.EqualTo(6));
            Assert.That(stop.Waiting(1), Is.EqualTo(6));

            for (int i = 0; i < 6; i++)
            {
                Assert.That(stop.TryTake(1, out Good crate), Is.True);
                Assert.That(crate, Is.SameAs(Timber));
            }
            Assert.That(stop.TryTake(1, out _), Is.False);
            Assert.That(stop.Waiting(0), Is.EqualTo(6), "the other queue is untouched");
        }

        [Test]
        public void ThePlayer_PicksWhichProductToLoad()
        {
            var s = Make(products: new[] { Timber, Ore });
            StopAtTheForest(s);
            Assert.That(s.Dock.RoomFor(Ore), Is.EqualTo(5));
            Hold(s, 0.5f, new DriveInput { LoadProduct = 2 });
            Wagon cargo = s.Train.Head.Next.Value;
            Assert.That(cargo.Cargo, Is.SameAs(Ore));
            Assert.That(s.Dock.RoomFor(Ore), Is.EqualTo(5 - cargo.Units));
            Assert.That(s.Dock.RoomFor(Timber), Is.Zero);
            Hold(s, 1f, new DriveInput { LoadProduct = 1 });
            Assert.That(s.Dock.State, Is.EqualTo(DockState.NoRoom), "one wagon, one kind of good");
        }

        [Test]
        public void Loading_NeedsAStandingTrain_PaysPerCrate_AndStopsWhenTheWagonIsFull()
        {
            var s = Make();
            StopAtTheForest(s);
            s.Journey.Motor.Speed = 10f;
            s.Step(0.02f, new DriveInput { LoadProduct = 1 });
            Assert.That(s.Dock.State, Is.EqualTo(DockState.TooFast));
            Assert.That(s.Gold, Is.EqualTo(300));

            s.Journey.Motor.Speed = 0f;
            Hold(s, 4f, new DriveInput { LoadProduct = 1 });
            Wagon cargo = s.Train.Head.Next.Value;
            Assert.That(cargo.Cargo, Is.SameAs(Timber));
            Assert.That(cargo.Units, Is.EqualTo(4), "20 capacity / 5 weight");
            Assert.That(s.Gold, Is.EqualTo(300 - 4 * 7));
            Assert.That(s.Dock.State, Is.EqualTo(DockState.NoRoom));
            Assert.That(s.Manifest[0].Units, Is.EqualTo(4));
        }

        [Test]
        public void Loading_StopsWithoutGold()
        {
            var s = Make(gold: 15);
            StopAtTheForest(s);
            Hold(s, 4f, new DriveInput { LoadProduct = 1 });
            Assert.That(s.Gold, Is.EqualTo(1));
            Assert.That(s.Dock.State, Is.EqualTo(DockState.NoGold));
        }

        [Test]
        public void Unloading_PaysOnlyForTheWantedGood()
        {
            var s = Make();
            Wagon cargo = s.Train.Head.Next.Value;
            cargo.Cargo = Timber;
            cargo.Units = 2;
            StopAtTheForest(s);
            Hold(s, 1f, new DriveInput { Unload = true });
            Assert.That(s.Dock.State, Is.EqualTo(DockState.NothingToUnload));
            Assert.That(cargo.Units, Is.EqualTo(2));

            cargo.Cargo = Ore;
            Hold(s, 2f, new DriveInput { Unload = true });
            Assert.That(cargo.IsEmptyCargo, Is.True);
            Assert.That(s.Gold, Is.EqualTo(300 + 2 * 30));
            Assert.That(s.Manifest.Count, Is.Zero);
        }

        [Test]
        public void StopPosition_IsMirrored_WhenTheTrainRunsBack()
        {
            var s = Make();
            s.Depart(s.Graph.Line(0));
            Assert.That(s.Dock.Distance, Is.EqualTo(120f).Within(0.01f));
            s.Train.PlaceHead(300f);
            s.Arrive();
            s.Depart(s.Graph.Line(0));
            Assert.That(s.Dock.Distance, Is.EqualTo(180f).Within(0.01f));
        }

        [Test]
        public void BestRoutes_TellTheTruth_PricesHoldUntilTheTrainArrives()
        {
            var s = Make();
            float promised = s.BestRoutes(1)[0].ProfitPerKm;
            int timber = s.Market.PriceOf(Timber), ore = s.Market.PriceOf(Ore);
            float cost = s.Planner.Cost(0, 1);
            s.Depart(s.Graph.Line(0));
            s.Train.PlaceHead(300f);
            s.Arrive();
            float best = System.Math.Max(0f, System.Math.Max(
                (s.Market.PriceOf(Timber) - timber) / 5f, (s.Market.PriceOf(Ore) - ore) / 4f));
            Assert.That(best / cost * 1000f, Is.EqualTo(promised).Within(0.01f));
        }

        [Test]
        public void ACity_PaysMoreForTheGoodItWants()
        {
            var s = Make(wantedAtB: 1);
            s.Depart(s.Graph.Line(0));
            s.Train.PlaceHead(300f);
            s.Arrive();
            Assert.That(s.WantedAt(1), Is.SameAs(Ore));
            Assert.That(s.Market.PriceOf(Ore), Is.GreaterThanOrEqualTo(Ore.BasePrice * 5 / 4));
        }
    }
}
