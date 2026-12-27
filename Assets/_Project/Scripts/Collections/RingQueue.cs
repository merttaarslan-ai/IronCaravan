using System;

namespace IronCaravan.Collections
{
    /// <summary>
    /// FIFO queue on a circular buffer. Used by the platform, telegraph, bandit waves and BFS.
    /// Enqueue: amortized O(1). Dequeue, TryPeek, indexer: O(1). Memory: O(n).
    /// </summary>
    public sealed class RingQueue<T>
    {
        private T[] _buffer;
        private int _head;
        private int _tail;
        private int _count;

        public RingQueue(int capacity = 4)
        {
            _buffer = new T[Math.Max(1, capacity)];
        }

        public int Count => _count;

        /// <summary>0 is the front of the line.</summary>
        public T this[int index]
        {
            get
            {
                if ((uint)index >= (uint)_count) throw new ArgumentOutOfRangeException(nameof(index));
                return _buffer[(_head + index) % _buffer.Length];
            }
        }

        public void Enqueue(T item)
        {
            if (_count == _buffer.Length) Grow();
            _buffer[_tail] = item;
            _tail = (_tail + 1) % _buffer.Length; // wrap
            _count++;
        }

        public T Dequeue()
        {
            if (!TryDequeue(out T item)) throw new InvalidOperationException("Queue is empty.");
            return item;
        }

        public bool TryDequeue(out T item)
        {
            if (_count == 0) { item = default; return false; }
            item = _buffer[_head];
            _buffer[_head] = default; // release the reference
            _head = (_head + 1) % _buffer.Length;
            _count--;
            return true;
        }

        public bool TryPeek(out T item)
        {
            if (_count == 0) { item = default; return false; }
            item = _buffer[_head];
            return true;
        }

        public void Clear()
        {
            Array.Clear(_buffer, 0, _buffer.Length);
            _head = _tail = _count = 0;
        }

        private void Grow()
        {
            var bigger = new T[_buffer.Length * 2];
            for (int i = 0; i < _count; i++) bigger[i] = _buffer[(_head + i) % _buffer.Length];
            _buffer = bigger;
            _head = 0;
            _tail = _count;
        }
    }
}
