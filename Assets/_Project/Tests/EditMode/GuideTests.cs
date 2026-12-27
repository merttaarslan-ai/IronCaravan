using System.IO;
using System.Text.RegularExpressions;
using IronCaravan.Simulation;
using NUnit.Framework;
using UnityEngine;

namespace IronCaravan.Tests.EditMode
{
    public sealed class GuideTests
    {
        private static readonly Good Timber = new Good(0, "Timber", 14, 5, 1), Coal = new Good(1, "Coal", 20, 4, 1);

        private static SessionSetup Setup() => new SessionSetup
        {
            StationNames = new[] { "A", "B", "C" },
            Graph = new RailGraph(3, new[] { new RailLine(0, 0, 1, 400), new RailLine(1, 1, 2, 150) }),
            Goods = new[] { Timber, Coal },
            Locomotive = new WagonSpec { Kind = WagonKind.Locomotive, Mass = 30 },
            Cargo = new WagonSpec { Kind = WagonKind.Cargo, Mass = 12, Capacity = 20, Price = 100 },
            Armored = new WagonSpec { Kind = WagonKind.Armored, Mass = 25, Price = 150 },
            Passenger = new WagonSpec { Kind = WagonKind.Passenger, Mass = 14, Capacity = 3, Price = 120 },
            Freight = new[] { new FreightSpec { Name = "Forest", Line = 0, At = 0.4f, Products = new[] { Timber }, Wanted = Coal, Capacity = 8 } },
            Waves = new[] { new WaveSpec { At = 0.8f, Riders = 2 } },
            StartCargoWagons = 2, StartGold = 1000, StationWants = new[] { -1, 1, -1 },
            CanyonLine = 1, CanyonRows = new[] { "S.G" }, CanyonTrackLimit = 1
        };

        private static void Hold(GameSession s, float seconds, DriveInput input = default)
        {
            for (float t = 0f; t < seconds; t += 0.02f) s.Step(0.02f, input);
        }

        private static void PutOnTheLine(GameSession s, float head)
        {
            s.Train.PlaceHead(head);
            s.Journey.Motor.Speed = 0f;
            s.Step(0.02f, default);
        }

        [Test]
        public void AtTheStation_PassengersThenGoodsThenDeparture()
        {
            var s = new GameSession(Setup());
            s.TryBuyWagon(WagonKind.Passenger, s.Train.Head);
            for (int i = 0; i < 3000 && s.Platform.Waiting + s.Vips.Waiting == 0; i++) s.Step(0.02f, default);
            Assert.That(s.NextStep(), Is.EqualTo(GuideStep.Board));
            Assert.That(s.TryBoard(out _), Is.True);
            Assert.That(s.NextStep(), Is.EqualTo(GuideStep.Buy));
            Assert.That(s.GuideGood(), Is.SameAs(Coal), "the next city pays extra for it");
            s.Buy(Coal);
            Assert.That(s.NextStep(), Is.EqualTo(GuideStep.Depart));
            s.Depart(s.Graph.Line(0));
            Assert.That(s.NextStep(), Is.EqualTo(GuideStep.Drive));
        }

        [Test]
        public void OnTheWay_BrakeThenLoad_AndNeitherComesBack()
        {
            var s = new GameSession(Setup());
            s.Depart(s.Graph.Line(0));
            PutOnTheLine(s, 20f);
            Assert.That(s.NextStep(), Is.EqualTo(GuideStep.None), "driving is learned, the stop is far away");
            PutOnTheLine(s, s.Dock.Distance - 40f);
            Assert.That(s.NextStep(), Is.EqualTo(GuideStep.Brake));
            PutOnTheLine(s, s.Dock.Distance + 2f);
            Assert.That(s.NextStep(), Is.EqualTo(GuideStep.Load));
            Hold(s, 0.5f, new DriveInput { LoadProduct = 1 });
            Assert.That(s.NextStep(), Is.EqualTo(GuideStep.None));
            PutOnTheLine(s, s.Dock.Distance - 40f);
            Assert.That(s.NextStep(), Is.EqualTo(GuideStep.None));
        }

        [Test]
        public void AFullTrain_IsNotToldToStop()
        {
            var s = new GameSession(Setup());
            while (s.Buy(Coal) > 0) { }
            s.Depart(s.Graph.Line(0));
            PutOnTheLine(s, s.Dock.Distance - 40f);
            Assert.That(s.NextStep(), Is.EqualTo(GuideStep.None));
        }

        [Test]
        public void Riders_ComeBeforeEverythingElse_UntilOneIsHit()
        {
            var s = new GameSession(Setup());
            s.Depart(s.Graph.Line(0));
            PutOnTheLine(s, 330f);
            Assert.That(s.Journey.Raid.HasRiders, Is.True);
            Assert.That(s.NextStep(), Is.EqualTo(GuideStep.Shoot));
            for (int i = 0; i < BanditRaid.MaxBandits; i++) if (s.Journey.Raid.Hit(i)) break;
            s.Step(0.02f, default);
            Assert.That(s.Journey.Raid.HasRiders, Is.True, "one rider is left");
            Assert.That(s.NextStep(), Is.Not.EqualTo(GuideStep.Shoot));
        }

        [Test]
        public void Selling_IsOnlyForGoodsFromElsewhere()
        {
            SessionSetup quiet = Setup();
            quiet.Waves = new WaveSpec[0]; // nobody takes the coal away
            var s = new GameSession(quiet);
            while (s.TryBoard(out _)) { }
            s.Buy(Coal);
            Assert.That(s.NextStep(), Is.EqualTo(GuideStep.Depart), "bought here, so not to be sold here");
            s.Depart(s.Graph.Line(0));
            for (int i = 0; i < 20000 && !s.Journey.HasArrived; i++) s.Step(0.02f, new DriveInput { Throttle = 1f });
            s.Arrive();
            Assert.That(s.NextStep(), Is.EqualTo(GuideStep.Sell));
            s.SellAll();
            Assert.That(s.NextStep(), Is.EqualTo(GuideStep.None));
        }

        [Test]
        public void WhatWasLearned_IsSaved_AndAnOldSaveStillLoads()
        {
            var s = new GameSession(Setup());
            while (s.TryBoard(out _)) { }
            s.Buy(Coal);
            string text = JsonUtility.ToJson(s.Save());
            var after = new GameSession(Setup(), JsonUtility.FromJson<SavedGame>(text));
            Assert.That(after.HasLearned(GuideStep.Buy), Is.True);
            Assert.That(after.NextStep(), Is.EqualTo(GuideStep.Depart), "still bought here");

            string old = Regex.Replace(text, @",""(BoughtHere|Learned)"":\w+", "");
            Assert.That(old, Does.Not.Contain("Learned"));
            var saved = JsonUtility.FromJson<SavedGame>(old);
            Assert.That(GameSession.Fits(Setup(), saved), Is.True);
            Assert.That(new GameSession(Setup(), saved).HasLearned(GuideStep.Buy), Is.False);
        }

        [Test]
        public void TheWordsOnTheArrow_HaveOnlyLettersOfItsFont()
        {
            string code = File.ReadAllText(Path.Combine(Application.dataPath, "_Project/Scripts/Runtime/UI/GuideArrow.cs"));
            Phrases.Load(File.ReadAllText(Path.Combine(Application.dataPath, "_Project/Data/Turkish.txt")), "tr-TR");
            try
            {
                foreach (Match m in Regex.Matches(code, @"\bT\(""([^""]*)"""))
                    if (m.Groups[1].Value != "Space") // the key cap has the other font
                        Assert.That(Phrases.T(m.Groups[1].Value), Does.Not.Match("[\u011f\u015f\u011e\u0130\u015e]"));
            }
            finally { Phrases.Load(null, null); }
        }
    }
}
