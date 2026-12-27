using System.Collections.Generic;

namespace IronCaravan.Collections
{
    /// <summary>
    /// Stable, in place. O(n) on nearly sorted data, O(n^2) worst case. Memory: O(1).
    /// </summary>
    public static class InsertionSort
    {
        public static void Run<T>(T[] items, int count, IComparer<T> comparer) =>
            Run(items, 0, count - 1, comparer);

        /// <summary>Sorts the inclusive range [low, high].</summary>
        public static void Run<T>(T[] items, int low, int high, IComparer<T> comparer)
        {
            for (int i = low + 1; i <= high; i++)
            {
                T current = items[i];
                int j = i - 1;
                while (j >= low && comparer.Compare(items[j], current) > 0)
                {
                    items[j + 1] = items[j];
                    j--;
                }
                items[j + 1] = current;
            }
        }
    }
}
