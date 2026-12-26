using System;

namespace IronCaravan.Collections
{
    /// <summary>
    /// LIFO stack on a growing array. Used by undo/redo, menu screens and object pools.
    /// Push: amortized O(1). TryPop, TryPeek: O(1). Clear: O(n). Memory: O(n).
    /// </summary>
    public sealed class ArrayStack<T>
    {
        private T[] _items;
        private int _count;

        public ArrayStack(int capacity = 4)
        {
            _items = new T[Math.Max(1, capacity)];
        }

        public int Count => _count;

        public void Push(T item)
        {
            if (_count == _items.Length) Array.Resize(ref _items, _items.Length * 2);
            _items[_count++] = item;
        }

        public bool TryPop(out T item)
        {
            if (_count == 0) { item = default; return false; }
            item = _items[--_count];
            _items[_count] = default; // release the reference
            return true;
        }

        public bool TryPeek(out T item)
        {
            if (_count == 0) { item = default; return false; }
            item = _items[_count - 1];
            return true;
        }

        public void Clear()
        {
            Array.Clear(_items, 0, _count);
            _count = 0;
        }
    }
}
