using System;

namespace IronCaravan.Collections
{
    /// <summary>
    /// Fixed-capacity deque: writing drops the oldest, reading back takes the newest.
    /// PushBack, TryPopBack, TryPeekBack: O(1), no allocation. Memory: O(capacity).
    /// </summary>
    public sealed class RingBuffer<T>
    {
        private readonly T[] _items;
        private int _start;
        private int _end;
        private int _count;

        public RingBuffer(int capacity)
        {
            if (capacity < 1) throw new ArgumentOutOfRangeException(nameof(capacity));
            _items = new T[capacity];
        }

        public int Count => _count;
        public int Capacity => _items.Length;

        public void PushBack(in T item)
        {
            _items[_end] = item;
            _end = (_end + 1) % _items.Length;
            if (_count == _items.Length) _start = (_start + 1) % _items.Length; // drop the oldest
            else _count++;
        }

        public bool TryPopBack(out T item)
        {
            if (_count == 0) { item = default; return false; }
            _end = (_end - 1 + _items.Length) % _items.Length;
            item = _items[_end];
            _items[_end] = default;
            _count--;
            return true;
        }

        public bool TryPeekBack(out T item)
        {
            if (_count == 0) { item = default; return false; }
            item = _items[(_end - 1 + _items.Length) % _items.Length];
            return true;
        }

        public void Clear()
        {
            Array.Clear(_items, 0, _items.Length);
            _start = _end = _count = 0;
        }
    }
}
