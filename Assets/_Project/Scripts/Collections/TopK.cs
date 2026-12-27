using System;

namespace IronCaravan.Collections
{
    /// <summary>Partial sort on a heap of size k. O(n log k) time, O(k) memory.</summary>
    public static class TopK
    {
        /// <summary>The k highest-scoring items, best first.</summary>
        public static T[] Largest<T>(T[] items, int count, int k, Func<T, float> score)
        {
            k = Math.Max(0, Math.Min(k, count));
            var result = new T[k];
            if (k == 0) return result;

            var heap = new MinHeap<int, float>(k + 1); // the weakest survivor sits on top
            for (int i = 0; i < count; i++)
            {
                heap.Push(i, score(items[i]));
                if (heap.Count > k) heap.Pop();
            }
            for (int i = k - 1; i >= 0; i--) result[i] = items[heap.Pop()];
            return result;
        }
    }
}
