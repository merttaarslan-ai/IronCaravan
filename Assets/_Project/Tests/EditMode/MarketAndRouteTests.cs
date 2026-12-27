using System;
using System.Collections.Generic;
using System.Diagnostics;
using IronCaravan.Simulation;
using NUnit.Framework;

namespace IronCaravan.Tests.EditMode
{
    public sealed class MarketAndRouteTests
    {
        private static string Names(MarketBoard b)
        {
            string s = "";
            for (int i = 0; i < b.Count; i++) s += b[i].Good.Name;
            return s;
        }

        [Test]
        public void SortByPriceThenRarity_KeepsPriceOrderInsideEachRarity()
        {
            var b = new MarketBoard(new[]
            {
                new MarketRow(new Good(0, "a", 10, 1, 2), 30), new MarketRow(new Good(1, "b", 10, 1, 1), 20),
                new MarketRow(new Good(2, "c", 10, 1, 2), 10), new MarketRow(new Good(3, "d", 10, 1, 1), 40)
            });
            b.SortBy(MarketColumn.Price, false);
            Assert.That(Names(b), Is.EqualTo("cbad"));
            b.SortBy(MarketColumn.Rarity, false);
            Assert.That(Names(b), Is.EqualTo("bdca"));
        }

        [Test]
        public void Leaderboard_FindsThePlayerAmongTenThousand()
        {
            var l = new Leaderboard(10000, 1);
            l.Update(1000000);
            Assert.That(l.PlayerRank, Is.EqualTo(1));
            l.Update(-1);
            Assert.That(l.PlayerRank, Is.EqualTo(10001));
            for (int i = 1; i < l.Count; i++)
                if (l[i].Gold > l[i - 1].Gold) Assert.Fail("Out of order at " + i);
        }

        [Test]
        public void Planner_AvoidsStorms_AndClosedLines()
        {
            var g = new RailGraph(4, new[]
            {
                new RailLine(0, 0, 1, 10), new RailLine(1, 1, 2, 10), new RailLine(2, 0, 2, 25),
                new RailLine(3, 2, 3, 5, false)
            });
            var w = new WeatherMap(4);
            var p = new RoutePlanner(g, w);
            var route = new RailLine[4];
            Assert.That(p.Fastest(0, 2, route), Is.EqualTo(2));
            Assert.That(p.FewestStops(0, 2, route), Is.EqualTo(1));
            w.SetStorm(0, true);
            Assert.That(p.Fastest(0, 2, route), Is.EqualTo(1));
            Assert.That(route[0].Id, Is.EqualTo(2));
            Assert.That(p.Fastest(0, 3, route), Is.EqualTo(-1));
            Assert.That(p.Fastest(0, 0, route), Is.Zero);
        }

        [Test]
        public void Planner_200Stations600Lines_UnderOneMillisecond()
        {
            var random = new Random(4);
            var lines = new RailLine[600];
            for (int i = 0; i < 600; i++)
                lines[i] = i < 199 ? new RailLine(i, i, i + 1, 10 + random.Next(90))
                    : new RailLine(i, random.Next(200), random.Next(200), 10 + random.Next(90));
            var p = new RoutePlanner(new RailGraph(200, lines), new WeatherMap(600));
            for (int i = 0; i < 50; i++) p.Cost(0, 199); // warm-up
            var watch = Stopwatch.StartNew();
            for (int i = 0; i < 100; i++) p.Cost(i, 199 - i / 2);
            double average = watch.Elapsed.TotalMilliseconds / 100;
            TestContext.WriteLine("Average search: " + average.ToString("F3") + " ms");
            Assert.That(average, Is.LessThan(1.0));
        }

        [Test]
        public void Scheduler_FiresInTimeOrder()
        {
            var s = new EventScheduler();
            var fired = new List<int>();
            s.Fired += e => fired.Add(e.Place);
            s.Schedule(new WorldEvent(WorldEventKind.StormStart, 3), 3f);
            s.Schedule(new WorldEvent(WorldEventKind.StormStart, 1), 1f);
            s.Schedule(new WorldEvent(WorldEventKind.StormStart, 2), 1f);
            s.Tick(0.5f);
            Assert.That(fired, Is.Empty);
            s.Tick(2f);
            Assert.That(fired, Is.EqualTo(new[] { 1, 2 }));
            s.Tick(3f);
            Assert.That(fired, Is.EqualTo(new[] { 1, 2, 3 }));
        }
    }
}
