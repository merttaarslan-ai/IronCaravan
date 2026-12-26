using System;

namespace IronCaravan.Collections
{
    public sealed class DLNode<T>
    {
        public T Value;
        public DLNode<T> Prev { get; internal set; }
        public DLNode<T> Next { get; internal set; }

        public DLNode(T value) { Value = value; }
    }

    /// <summary>
    /// Doubly linked list: the train itself. A node must belong to the list it is passed to.
    /// AddLast, InsertAfter, Remove, SwapWithNext, Concat: O(1). SplitAfter: O(k) to count the detached part,
    /// relinking is O(1). Reverse: O(n). Memory: O(n).
    /// </summary>
    public sealed class DoublyLinkedList<T>
    {
        public DLNode<T> Head { get; private set; }
        public DLNode<T> Tail { get; private set; }
        public int Count { get; private set; }

        public DLNode<T> AddLast(T value)
        {
            var node = new DLNode<T>(value);
            AddLast(node);
            return node;
        }

        /// <summary>Links an existing, detached node. No allocation.</summary>
        public void AddLast(DLNode<T> node)
        {
            node.Prev = Tail;
            node.Next = null;
            if (Tail == null) Head = node; else Tail.Next = node;
            Tail = node;
            Count++;
        }

        public DLNode<T> InsertAfter(DLNode<T> node, T value)
        {
            var added = new DLNode<T>(value);
            InsertAfter(node, added);
            return added;
        }

        /// <summary>Links an existing, detached node. No allocation.</summary>
        public void InsertAfter(DLNode<T> node, DLNode<T> added)
        {
            if (node == null) throw new ArgumentNullException(nameof(node));
            if (node == Tail) { AddLast(added); return; }
            added.Prev = node;
            added.Next = node.Next;
            node.Next.Prev = added;
            node.Next = added;
            Count++;
        }

        /// <summary>Two neighbours change places. Only links move, the values stay in their nodes.</summary>
        public bool SwapWithNext(DLNode<T> node)
        {
            DLNode<T> next = node?.Next;
            if (next == null) return false;
            Remove(node);
            InsertAfter(next, node);
            return true;
        }

        public void Remove(DLNode<T> node)
        {
            if (node == null) throw new ArgumentNullException(nameof(node));
            if (node.Prev == null) Head = node.Next; else node.Prev.Next = node.Next;
            if (node.Next == null) Tail = node.Prev; else node.Next.Prev = node.Prev;
            node.Prev = node.Next = null;
            Count--;
        }

        /// <summary>Cuts the coupling behind <paramref name="node"/> and returns the rest.</summary>
        public DoublyLinkedList<T> SplitAfter(DLNode<T> node)
        {
            if (node == null) throw new ArgumentNullException(nameof(node));
            var rest = new DoublyLinkedList<T>();
            if (node.Next == null) return rest;

            rest.Head = node.Next;
            rest.Tail = Tail;
            rest.Head.Prev = null;
            node.Next = null;
            Tail = node;

            for (var n = rest.Head; n != null; n = n.Next) rest.Count++;
            Count -= rest.Count;
            return rest;
        }

        /// <summary>Couples the other list to the end. The other list is left empty.</summary>
        public void Concat(DoublyLinkedList<T> other)
        {
            if (other == null) throw new ArgumentNullException(nameof(other));
            if (other == this) throw new ArgumentException("A list cannot be joined to itself.");
            if (other.Head == null) return;

            if (Tail == null) Head = other.Head;
            else { Tail.Next = other.Head; other.Head.Prev = Tail; }
            Tail = other.Tail;
            Count += other.Count;
            other.Clear();
        }

        public void Reverse()
        {
            for (var n = Head; n != null;)
            {
                var next = n.Next;
                n.Next = n.Prev;
                n.Prev = next;
                n = next;
            }
            (Head, Tail) = (Tail, Head);
        }

        /// <summary>Forgets the nodes in O(1). It does not touch their links.</summary>
        public void Clear()
        {
            Head = Tail = null;
            Count = 0;
        }
    }
}
