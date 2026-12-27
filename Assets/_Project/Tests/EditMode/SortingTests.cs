using System;
using System.Collections.Generic;
using System.Linq;
using IronCaravan.Collections;
using NUnit.Framework;

namespace IronCaravan.Tests.EditMode
{
    public sealed class SortingTests
    {
        private struct Row { public int Key, Index; }

        private sealed class ByKey : IComparer<Row>
        {
            public int Compare(Row a, Row b) => a.Key.CompareTo(b.Key);
        }

        private static Row[] MakeRows(int n, int keys, int seed = 3)
        {
            var random = new Random(seed);
            var rows = new Row[n];
            for (int i = 0; i < n; i++) rows[i] = new Row { Key = random.Next(keys), Index = i };
            return rows;
        }

        private static void AssertSorted(Row[] rows, bool stable)
        {
            for (int i = 1; i < rows.Length; i++)
            {
                if (rows[i].Key < rows[i - 1].Key) Assert.Fail("Out of order at " + i);
                if (stable && rows[i].Key == rows[i - 1].Key && rows[i].Index < rows[i - 1].Index)
                    Assert.Fail("Not stable at " + i);
            }
            Assert.That(rows.Select(r => r.Index).Distinct().Count(), Is.EqualTo(rows.Length));
        }

        [TestCase(0)] [TestCase(1)] [TestCase(2)] [TestCase(17)] [TestCase(500)]
        public void StableSorts_KeepTheOrderOfEqualRows(int n)
        {
            var a = MakeRows(n, 10); InsertionSort.Run(a, n, new ByKey()); AssertSorted(a, true);
            var b = MakeRows(n, 10); MergeSort.Run(b, n, new ByKey()); AssertSorted(b, true);

            var list = new DoublyLinkedList<Row>();
            foreach (Row r in MakeRows(n, 10)) list.AddLast(r);
            LinkedMergeSort.Run(list, new ByKey());
            var c = new List<Row>();
            for (var node = list.Tail; node != null; node = node.Prev) c.Add(node.Value);
            c.Reverse();
            Assert.That(c.Count, Is.EqualTo(n));
            AssertSorted(c.ToArray(), true);
        }

        [TestCase(0, 1)] [TestCase(1, 1)] [TestCase(40, 1)] [TestCase(10000, 1000000)] [TestCase(10000, 3)]
        public void QuickSort_Sorts(int n, int keys)
        {
            var rows = MakeRows(n, keys);
            QuickSort.Run(rows, n, new ByKey());
            AssertSorted(rows, false);
            QuickSort.Run(rows, n, new ByKey()); // already sorted input
            AssertSorted(rows, false);
        }

        [Test]
        public void TopK_MatchesFullSort()
        {
            var rows = MakeRows(300, 100000);
            var expected = rows.OrderByDescending(r => r.Key).Take(5).Select(r => r.Key);
            Assert.That(TopK.Largest(rows, rows.Length, 5, r => r.Key).Select(r => r.Key),
                Is.EqualTo(expected));
            Assert.That(TopK.Largest(rows, 2, 5, r => r.Key).Length, Is.EqualTo(2));
            Assert.That(TopK.Largest(rows, 0, 5, r => r.Key), Is.Empty);
        }
    }
}
