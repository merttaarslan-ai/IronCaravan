using System;
using IronCaravan.Simulation;
using NUnit.Framework;

namespace IronCaravan.Tests.EditMode
{
    public sealed class TrackEditorTests
    {
        private static string Snapshot(TrackGrid g)
        {
            string s = g.TrackCount + ":";
            for (int i = 0; i < g.CellCount; i++) s += (int)g[i];
            return s;
        }

        [Test]
        public void Undo200Steps_RestoresTheMapExactly_AndRedoRepeatsIt()
        {
            var random = new Random(5);
            var p = new CanyonPuzzle(new TrackGrid(new[] { "S....", ".#.#.", "....G" }, 8));
            string before = Snapshot(p.Grid);
            int done = 0;
            while (done < 200) if (p.Toggle(random.Next(p.Grid.CellCount))) done++;
            string after = Snapshot(p.Grid);
            for (int i = 0; i < 200; i++) Assert.That(p.History.Undo(), Is.True);
            Assert.That(p.History.Undo(), Is.False);
            Assert.That(Snapshot(p.Grid), Is.EqualTo(before));
            while (p.History.Redo()) { }
            Assert.That(Snapshot(p.Grid), Is.EqualTo(after));
        }

        [Test]
        public void NewEdit_ClearsRedo()
        {
            var p = new CanyonPuzzle(new TrackGrid(new[] { "S..G" }, 2));
            p.Toggle(1); p.History.Undo(); p.Toggle(2);
            Assert.That(p.History.RedoCount, Is.Zero);
        }

        [Test]
        public void Solved_OnlyWhenConnected_AndWithinTheLimit()
        {
            var p = new CanyonPuzzle(new TrackGrid(new[] { "S..G", "...." }, 2));
            Assert.That(p.IsSolved(), Is.False);
            p.Toggle(1); p.Toggle(5);
            Assert.That(p.Toggle(2), Is.False, "over the rail limit");
            Assert.That(p.IsSolved(), Is.False);
            p.Toggle(5); p.Toggle(2);
            Assert.That(p.IsSolved(), Is.True);
        }
    }
}
