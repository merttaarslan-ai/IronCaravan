using IronCaravan.Collections;
using UnityEngine;

namespace IronCaravan.Runtime
{
    /// <summary>
    /// Reuses instances instead of Instantiate / Destroy. The free ones wait on a stack, so the
    /// most recently used one, still warm in the cache, comes back first. Get, Release: O(1).
    /// </summary>
    public sealed class ObjectPool<T> where T : Component
    {
        private readonly T _prefab;
        private readonly Transform _parent;
        private readonly ArrayStack<T> _free;

        public ObjectPool(T prefab, Transform parent, int warmUp)
        {
            _prefab = prefab;
            _parent = parent;
            _free = new ArrayStack<T>(warmUp);
            for (int i = 0; i < warmUp; i++) Release(Object.Instantiate(prefab, parent));
        }

        public T Get()
        {
            if (!_free.TryPop(out T item)) item = Object.Instantiate(_prefab, _parent);
            item.gameObject.SetActive(true);
            return item;
        }

        public void Release(T item)
        {
            item.gameObject.SetActive(false);
            _free.Push(item);
        }
    }
}
