using IronCaravan.Simulation;
using NUnit.Framework;
using UnityEngine;

namespace IronCaravan.Tests.EditMode
{
    public sealed class SavingTests
    {
        private static SessionSetup Setup()
        {
            var goods = new[] { new Good(0, "Salt", 10, 2, 1), new Good(1, "Silk", 60, 1, 3) };
            return new SessionSetup
            {
                StationNames = new[] { "A", "B", "C" },
                Graph = new RailGraph(3, new[] { new RailLine(0, 0, 1, 150), new RailLine(1, 1, 2, 150) }),
                Goods = goods,
                Freight = new[] { new FreightSpec { Name = "Mine", Line = 0, At = 0.5f, Products = goods, Wanted = goods[1] } },
                Locomotive = new WagonSpec { Kind = WagonKind.Locomotive, Mass = 30 },
                Cargo = new WagonSpec { Kind = WagonKind.Cargo, Mass = 12, Capacity = 20, Price = 100 },
                Armored = new WagonSpec { Kind = WagonKind.Armored, Mass = 25, Price = 150 },
                Passenger = new WagonSpec { Kind = WagonKind.Passenger, Mass = 14, Capacity = 3, Price = 120 },
                CanyonLine = 1, CanyonRows = new[] { "S..G" }, CanyonTrackLimit = 2
            };
        }

        /// <summary>The same way the game takes: through the text of the file.</summary>
        private static string ToText(GameSession s) => JsonUtility.ToJson(s.Save());
        private static GameSession FromText(string text) =>
            new GameSession(Setup(), JsonUtility.FromJson<SavedGame>(text));

        private static GameSession PlayedGame()
        {
            var s = new GameSession(Setup());
            s.TryBuyWagon(WagonKind.Armored, s.Train.Head);
            s.Depart(s.Graph.Line(0));
            while (!s.Journey.HasArrived) s.Step(0.02f, new DriveInput { Throttle = 1f });
            s.Arrive();
            for (int i = 0; i < 2500; i++) s.Step(0.02f, default); // long enough for a storm
            s.Buy(s.Market[0].Good);
            s.TryBoard(out _);
            s.Canyon.Toggle(1);
            return s;
        }

        [Test]
        public void SavedAndRestored_IsTheSameGame()
        {
            GameSession before = PlayedGame();
            string text = ToText(before);
            GameSession after = FromText(text);

            Assert.That(ToText(after), Is.EqualTo(text), "saving again gives the same file");
            Assert.That(after.Station, Is.EqualTo(1));
            Assert.That(after.Gold, Is.EqualTo(before.Gold));
            Assert.That(after.ConnectedCities, Is.EqualTo(2));
            Assert.That(after.Train.Wagons.Count, Is.EqualTo(before.Train.Wagons.Count));
            Assert.That(after.Train.Head.Next.Value.Kind, Is.EqualTo(WagonKind.Armored));
            Assert.That(after.Manifest[0].Units, Is.EqualTo(before.Manifest[0].Units));
            Assert.That(after.Market[0].Price, Is.EqualTo(before.Market[0].Price));
            Assert.That(after.Canyon.Grid[1], Is.EqualTo(TrackCell.Track));
            Assert.That(after.Scheduler.Pending, Is.EqualTo(before.Scheduler.Pending));
        }

        [Test]
        public void ARestoredGame_CanBeFinished()
        {
            GameSession s = FromText(ToText(PlayedGame()));
            s.Canyon.Toggle(2);
            Assert.That(s.TryOpenCanyon(), Is.True);
            s = FromText(ToText(s));
            s.Depart(s.NextLineTo(2));
            while (!s.Journey.HasArrived) s.Step(0.02f, new DriveInput { Throttle = 1f });
            s.Arrive();
            Assert.That(s.IsWon, Is.True);
        }

        [Test]
        public void OnTheWay_ThereIsNoSaving()
        {
            var s = new GameSession(Setup());
            s.Depart(s.Graph.Line(0));
            Assert.That(s.CanSave, Is.False);
            Assert.That(() => s.Save(), Throws.InvalidOperationException);
        }

        [Test]
        public void Robberies_AreNotForgotten()
        {
            var s = new GameSession(Setup());
            s.Depart(s.Graph.Line(0));
            s.Train.CutBefore(s.Train.Wagons.Tail, 0f);
            while (!s.Journey.HasArrived) s.Step(0.02f, new DriveInput { Throttle = 1f });
            s.Arrive();
            Assert.That(FromText(ToText(s)).Robberies, Is.EqualTo(1));
        }

        [Test]
        public void AFileThatDoesNotFit_IsRefused()
        {
            SavedGame saved = new GameSession(Setup()).Save();
            Assert.That(GameSession.Fits(Setup(), saved), Is.True);
            Assert.That(GameSession.Fits(Setup(), null), Is.False);
            Assert.That(GameSession.Fits(Setup(), JsonUtility.FromJson<SavedGame>("{}")), Is.False);
            saved.Prices = new int[1];
            Assert.That(GameSession.Fits(Setup(), saved), Is.False);
            saved = new GameSession(Setup()).Save();
            saved.Version++;
            Assert.That(GameSession.Fits(Setup(), saved), Is.False);
        }
    }
}
