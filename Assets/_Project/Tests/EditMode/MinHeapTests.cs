using System;
using IronCaravan.Collections;
using NUnit.Framework;

namespace IronCaravan.Tests.EditMode
{
    public sealed class MinHeapTests
    {
        [Test]
        public void Pop_RandomInput_ComesOutOrdered()
        {
            var random = new Random(7);
            var heap = new MinHeap<int, float>();
            for (int i = 0; i < 1000; i++) heap.Push(i, random.Next(0, 200));
            float previous = float.MinValue;
            int popped = 0;
            while (heap.TryPop(out _, out float p))
            {
                Assert.That(p, Is.GreaterThanOrEqualTo(previous));
                previous = p;
                popped++;
            }
            Assert.That(popped, Is.EqualTo(1000));
        }

        [Test]
        public void Pop_EqualPriority_KeepsArrivalOrder()
        {
            var heap = new MinHeap<int, int>();
            for (int i = 0; i < 20; i++) heap.Push(i, 1);
            for (int i = 0; i < 20; i++) Assert.That(heap.Pop(), Is.EqualTo(i));
        }

        [Test]
        public void TryUpdatePriority_MovesBothWays()
        {
            var heap = new MinHeap<string, int>();
            heap.Push("a", 1); heap.Push("b", 2); heap.Push("c", 3);
            Assert.That(heap.TryUpdatePriority("c", 0), Is.True);
            Assert.That(heap.TryUpdatePriority("a", 9), Is.True);
            Assert.That(heap.TryUpdatePriority("x", 0), Is.False);
            Assert.That(new[] { heap.Pop(), heap.Pop(), heap.Pop() },
                Is.EqualTo(new[] { "c", "b", "a" }));
        }

        /// <summary>Both ways of finding an item must give the same order, also after Clear.</summary>
        [Test]
        public void WithAndWithoutIds_TheOrderIsTheSame()
        {
            var random = new Random(3);
            var quick = new MinHeap<int, int>(1, i => i);
            var plain = new MinHeap<int, int>();
            for (int round = 0; round < 3; round++)
            {
                quick.Clear();
                plain.Clear();
                for (int i = 0; i < 300; i++) { int p = random.Next(50); quick.Push(i, p); plain.Push(i, p); }
                for (int i = 0; i < 1000; i++)
                {
                    int item = random.Next(320), p = random.Next(50);
                    Assert.That(quick.TryUpdatePriority(item, p), Is.EqualTo(plain.TryUpdatePriority(item, p)));
                    if (i % 10 == 0) Assert.That(quick.Pop(), Is.EqualTo(plain.Pop()));
                }
                while (plain.TryPop(out int expected, out _)) Assert.That(quick.Pop(), Is.EqualTo(expected));
                Assert.That(quick.Count, Is.Zero);
            }
        }

        [Test]
        public void EmptyPop_AndDuplicatePush_Throw()
        {
            var heap = new MinHeap<int, int>(1, i => i);
            Assert.Throws<InvalidOperationException>(() => heap.Pop());
            heap.Push(1, 1);
            Assert.Throws<ArgumentException>(() => heap.Push(1, 2));
        }
    }
}
