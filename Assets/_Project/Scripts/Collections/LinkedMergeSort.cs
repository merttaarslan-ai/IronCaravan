using System.Collections.Generic;

namespace IronCaravan.Collections
{
    /// <summary>
    /// Stable merge sort that relinks nodes instead of copying values (shunting yard).
    /// O(n log n). Memory: O(log n) for the recursion.
    /// </summary>
    public static class LinkedMergeSort
    {
        public static void Run<T>(DoublyLinkedList<T> list, IComparer<T> comparer)
        {
            if (list.Count < 2) return;
            DLNode<T> node = Sort(list.Head, list.Count, comparer);
            list.Clear();
            while (node != null)
            {
                DLNode<T> next = node.Next;
                list.AddLast(node); // also repairs the Prev links
                node = next;
            }
        }

        private static DLNode<T> Sort<T>(DLNode<T> head, int count, IComparer<T> comparer)
        {
            if (count == 1) { head.Next = null; return head; }

            int half = count / 2;
            DLNode<T> right = head;
            for (int i = 0; i < half; i++) right = right.Next;

            // The right half goes first: sorting the left one cuts the link into it.
            right = Sort(right, count - half, comparer);
            return Merge(Sort(head, half, comparer), right, comparer);
        }

        private static DLNode<T> Merge<T>(DLNode<T> a, DLNode<T> b, IComparer<T> comparer)
        {
            DLNode<T> head = null, tail = null;
            while (a != null || b != null)
            {
                bool takeA = b == null || (a != null && comparer.Compare(a.Value, b.Value) <= 0);
                DLNode<T> taken = takeA ? a : b;
                if (takeA) a = a.Next; else b = b.Next;
                if (tail == null) head = taken; else tail.Next = taken;
                tail = taken;
            }
            return head;
        }
    }
}
