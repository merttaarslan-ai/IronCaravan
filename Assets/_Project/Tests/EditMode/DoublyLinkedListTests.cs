using System.Collections.Generic;
using IronCaravan.Collections;
using NUnit.Framework;

namespace IronCaravan.Tests.EditMode
{
    public sealed class DoublyLinkedListTests
    {
        private static DoublyLinkedList<int> Make(params int[] values)
        {
            var list = new DoublyLinkedList<int>();
            foreach (int v in values) list.AddLast(v);
            return list;
        }

        /// <summary>Walks both directions, so a broken Prev link fails the test too.</summary>
        private static void AssertList(DoublyLinkedList<int> list, params int[] expected)
        {
            var forward = new List<int>();
            for (var n = list.Head; n != null; n = n.Next) forward.Add(n.Value);
            var backward = new List<int>();
            for (var n = list.Tail; n != null; n = n.Prev) backward.Add(n.Value);
            backward.Reverse();
            Assert.That(forward, Is.EqualTo(expected));
            Assert.That(backward, Is.EqualTo(expected));
            Assert.That(list.Count, Is.EqualTo(expected.Length));
        }

        [Test]
        public void InsertAfter_MiddleAndTail()
        {
            var l = Make(1, 3);
            l.InsertAfter(l.Head, 2);
            l.InsertAfter(l.Tail, 4);
            AssertList(l, 1, 2, 3, 4);
        }

        [Test]
        public void Remove_HeadMiddleTailAndLastOne()
        {
            var l = Make(1, 2, 3, 4);
            l.Remove(l.Head); l.Remove(l.Head.Next); l.Remove(l.Tail);
            AssertList(l, 2);
            l.Remove(l.Head);
            AssertList(l);
        }

        [Test]
        public void SplitThenConcat_RestoresTheTrain()
        {
            var l = Make(1, 2, 3, 4);
            var rest = l.SplitAfter(l.Head.Next);
            AssertList(l, 1, 2);
            AssertList(rest, 3, 4);
            l.Concat(rest);
            AssertList(l, 1, 2, 3, 4);
            AssertList(rest);
        }

        [Test]
        public void SplitAfter_Tail_ReturnsEmpty()
        {
            var l = Make(1, 2);
            AssertList(l.SplitAfter(l.Tail));
            AssertList(l, 1, 2);
        }

        [Test]
        public void Concat_IntoEmpty()
        {
            var l = Make();
            l.Concat(Make(1, 2));
            AssertList(l, 1, 2);
        }

        [Test]
        public void Reverse_EmptySingleAndMany()
        {
            var empty = Make(); empty.Reverse(); AssertList(empty);
            var one = Make(1); one.Reverse(); AssertList(one, 1);
            var many = Make(1, 2, 3); many.Reverse(); AssertList(many, 3, 2, 1);
        }
    }
}
