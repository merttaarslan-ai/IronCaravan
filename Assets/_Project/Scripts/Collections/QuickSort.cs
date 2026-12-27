using System.Collections.Generic;

namespace IronCaravan.Collections
{
    /// <summary>
    /// Hybrid quick sort: median-of-three pivot, insertion sort for small ranges. Not stable.
    /// Average O(n log n), worst O(n^2). Memory: O(log n), it recurses into the smaller side.
    /// </summary>
    public static class QuickSort
    {
        private const int SmallRange = 16;

        public static void Run<T>(T[] items, int count, IComparer<T> comparer) =>
            Sort(items, 0, count - 1, comparer);

        private static void Sort<T>(T[] items, int low, int high, IComparer<T> comparer)
        {
            while (high - low > SmallRange)
            {
                int split = Partition(items, low, high, comparer);
                if (split - low < high - split)
                {
                    Sort(items, low, split, comparer);
                    low = split + 1;
                }
                else
                {
                    Sort(items, split + 1, high, comparer);
                    high = split;
                }
            }
            InsertionSort.Run(items, low, high, comparer);
        }

        private static int Partition<T>(T[] items, int low, int high, IComparer<T> comparer)
        {
            int middle = low + (high - low) / 2;
            if (comparer.Compare(items[middle], items[low]) < 0) Swap(items, middle, low);
            if (comparer.Compare(items[high], items[low]) < 0) Swap(items, high, low);
            if (comparer.Compare(items[high], items[middle]) < 0) Swap(items, high, middle);

            T pivot = items[middle];
            int i = low - 1, j = high + 1;
            while (true)
            {
                do i++; while (comparer.Compare(items[i], pivot) < 0);
                do j--; while (comparer.Compare(items[j], pivot) > 0);
                if (i >= j) return j;
                Swap(items, i, j);
            }
        }

        private static void Swap<T>(T[] items, int a, int b) =>
            (items[a], items[b]) = (items[b], items[a]);
    }
}
