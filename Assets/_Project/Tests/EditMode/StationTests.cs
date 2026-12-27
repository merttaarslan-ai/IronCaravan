using System.Collections.Generic;
using IronCaravan.Simulation;
using NUnit.Framework;

namespace IronCaravan.Tests.EditMode
{
    public sealed class StationTests
    {
        private static Passenger P(int id, float patience) => new Passenger(id, "P" + id, 10, patience, false);

        [Test]
        public void ImpatientPassengers_AreSkipped()
        {
            var q = new PlatformQueue();
            q.Arrive(P(1, 100)); q.Arrive(P(2, 1)); q.Arrive(P(3, 100));
            q.Tick(2f);
            Assert.That(q.Waiting, Is.EqualTo(2));
            Assert.That(q.TryBoard(out var a) && a.Id == 1, Is.True);
            Assert.That(q.TryBoard(out var b) && b.Id == 3, Is.True);
            Assert.That(q.TryBoard(out _), Is.False);
            Assert.That(q.Waiting, Is.Zero);
        }

        [Test]
        public void VipLine_RankFirst_ThenArrival()
        {
            var v = new VipLine();
            v.Arrive(P(1, 0), 2); v.Arrive(P(2, 0), 0); v.Arrive(P(3, 0), 0);
            var order = new List<int>();
            while (v.TryBoard(out var p)) order.Add(p.Id);
            Assert.That(order, Is.EqualTo(new[] { 2, 3, 1 }));
        }

        [Test]
        public void Telegraph_ShowsOneMessageAtATime()
        {
            var t = new TelegraphFeed();
            var shown = new List<string>();
            t.Shown += shown.Add;
            t.Send("a"); t.Send("b");
            t.Tick(0.1f); t.Tick(0.1f);
            Assert.That(shown, Is.EqualTo(new[] { "a" }));
            for (int i = 0; i < 10; i++) t.Tick(1f);
            Assert.That(shown, Is.EqualTo(new[] { "a", "b", "" }));
        }
    }
}
