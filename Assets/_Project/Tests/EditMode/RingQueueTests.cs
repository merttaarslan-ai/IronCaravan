using System;
using IronCaravan.Collections;
using NUnit.Framework;

namespace IronCaravan.Tests.EditMode
{
    public sealed class RingQueueTests
    {
        private static int[] Drain(RingQueue<int> q)
        {
            var result = new int[q.Count];
            for (int i = 0; i < result.Length; i++) result[i] = q.Dequeue();
            return result;
        }

        [Test]
        public void Enqueue_AfterWrap_GrowKeepsOrder()
        {
            var q = new RingQueue<int>(capacity: 4);
            q.Enqueue(1); q.Enqueue(2); q.Enqueue(3);
            q.Dequeue(); q.Dequeue(); // head moved on
            for (int i = 4; i <= 7; i++) q.Enqueue(i); // wrap + grow
            Assert.That(q[0], Is.EqualTo(3));
            Assert.That(q[4], Is.EqualTo(7));
            Assert.That(Drain(q), Is.EqualTo(new[] { 3, 4, 5, 6, 7 }));
        }

        [Test]
        public void Dequeue_Empty_ThrowsAndKeepsCountAtZero()
        {
            var q = new RingQueue<int>();
            Assert.Throws<InvalidOperationException>(() => q.Dequeue());
            Assert.That(q.TryDequeue(out _), Is.False);
            Assert.That(q.Count, Is.Zero);
        }

        [Test]
        public void Indexer_OutOfRange_Throws()
        {
            var q = new RingQueue<int>();
            q.Enqueue(1);
            Assert.Throws<ArgumentOutOfRangeException>(() => { int _ = q[1]; });
        }
    }
}
