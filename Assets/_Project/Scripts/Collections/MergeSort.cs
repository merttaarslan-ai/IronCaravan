using System;
using System.Collections.Generic;

namespace IronCaravan.Collections
{
    /// <summary>
    /// Stable bottom-up merge sort: equal rows keep their previous order.
    /// O(n log n) always. Memory: O(n) for the buffer.
    /// </summary>
    public static class MergeSort
    {
        public static void Run<T>(T[] items, int count, IComparer<T> comparer)
        {
            T[] source = items;
            T[] target = new T[count];

            for (int width = 1; width < count; width *= 2)
            {
                for (int left = 0; left < count; left += width * 2)
                {
                    int middle = Math.Min(left + width, count);
                    int right = Math.Min(left + width * 2, count);
                    int a = left, b = middle;
                    for (int k = left; k < right; k++)
                    {
                        // "<=" keeps the left one first on a tie: that is what makes it stable.
                        bool takeLeft = a < middle &&
                            (b >= right || comparer.Compare(source[a], source[b]) <= 0);
                        target[k] = takeLeft ? source[a++] : source[b++];
                    }
                }
                (source, target) = (target, source);
            }

            if (source != items) Array.Copy(source, items, count);
        }
    }
}
