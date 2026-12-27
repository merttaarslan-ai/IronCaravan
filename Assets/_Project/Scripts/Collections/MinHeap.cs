using System;
using System.Collections.Generic; // only EqualityComparer

namespace IronCaravan.Collections
{
    /// <summary>
    /// Binary min-heap with decrease-key. Equal priorities leave in arrival order.
    /// Push, Pop, TryUpdatePriority: O(log n). TryPeek: O(1). Memory: O(n).
    /// To move an item the heap must know where it lies. With idOf (small numbers from 0 on) a plain array
    /// maps each item to its slot, and items must be unique. Without idOf the heap has to look for it: O(n).
    /// </summary>
    public sealed class MinHeap<TItem, TPriority> where TPriority : IComparable<TPriority>
    {
        private struct Entry
        {
            public TItem Item;
            public TPriority Priority;
            public long Order;
        }

        private readonly Func<TItem, int> _idOf;
        private int[] _slots; // by id: slot + 1, 0 = not in the heap
        private Entry[] _entries;
        private int _count;
        private long _nextOrder;

        public MinHeap(int capacity = 4, Func<TItem, int> idOf = null)
        {
            capacity = Math.Max(1, capacity);
            _entries = new Entry[capacity];
            _idOf = idOf;
            _slots = idOf == null ? null : new int[capacity];
        }

        public int Count => _count;

        public void Push(TItem item, TPriority priority)
        {
            if (_idOf != null)
            {
                int id = _idOf(item);
                if (id >= _slots.Length) Array.Resize(ref _slots, Math.Max(id + 1, _slots.Length * 2));
                if (_slots[id] != 0) throw new ArgumentException("Item is already in the heap.");
            }
            if (_count == _entries.Length) Array.Resize(ref _entries, _entries.Length * 2);
            SiftUp(_count++, new Entry { Item = item, Priority = priority, Order = _nextOrder++ });
        }

        public TItem Pop()
        {
            if (!TryPop(out TItem item, out _)) throw new InvalidOperationException("Heap is empty.");
            return item;
        }

        public bool TryPop(out TItem item, out TPriority priority)
        {
            if (!TryPeek(out item, out priority)) return false;
            if (_idOf != null) _slots[_idOf(item)] = 0;
            Entry last = _entries[--_count];
            _entries[_count] = default;
            if (_count > 0) SiftDown(0, last);
            return true;
        }

        public bool TryPeek(out TItem item, out TPriority priority)
        {
            if (_count == 0) { item = default; priority = default; return false; }
            item = _entries[0].Item;
            priority = _entries[0].Priority;
            return true;
        }

        /// <summary>Moves an item to a new priority. False when the item is not in the heap.</summary>
        public bool TryUpdatePriority(TItem item, TPriority priority)
        {
            int slot = SlotOf(item);
            if (slot < 0) return false;
            Entry entry = _entries[slot];
            int change = priority.CompareTo(entry.Priority);
            entry.Priority = priority;
            if (change <= 0) SiftUp(slot, entry); else SiftDown(slot, entry);
            return true;
        }

        public void Clear()
        {
            Array.Clear(_entries, 0, _count);
            if (_slots != null) Array.Clear(_slots, 0, _slots.Length);
            _count = 0;
        }

        private int SlotOf(TItem item)
        {
            if (_idOf != null)
            {
                int id = _idOf(item);
                return id < _slots.Length ? _slots[id] - 1 : -1;
            }
            for (int i = 0; i < _count; i++)
                if (EqualityComparer<TItem>.Default.Equals(_entries[i].Item, item)) return i;
            return -1;
        }

        private static bool IsBefore(in Entry a, in Entry b)
        {
            int c = a.Priority.CompareTo(b.Priority);
            return c != 0 ? c < 0 : a.Order < b.Order;
        }

        private void SiftUp(int slot, Entry entry)
        {
            while (slot > 0)
            {
                int parent = (slot - 1) / 2;
                if (!IsBefore(entry, _entries[parent])) break;
                Place(slot, _entries[parent]);
                slot = parent;
            }
            Place(slot, entry);
        }

        private void SiftDown(int slot, Entry entry)
        {
            while (true)
            {
                int child = slot * 2 + 1;
                if (child >= _count) break;
                if (child + 1 < _count && IsBefore(_entries[child + 1], _entries[child])) child++;
                if (!IsBefore(_entries[child], entry)) break;
                Place(slot, _entries[child]);
                slot = child;
            }
            Place(slot, entry);
        }

        private void Place(int slot, in Entry entry)
        {
            _entries[slot] = entry;
            if (_idOf != null) _slots[_idOf(entry.Item)] = slot + 1;
        }
    }
}
