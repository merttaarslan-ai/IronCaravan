using System;
using IronCaravan.Collections;

namespace IronCaravan.Simulation
{
    public sealed class FreightSpec
    {
        public string Name;
        public int Line;

        /// <summary>Where on the line it stands, from station A (0) to station B (1).</summary>
        public float At;

        /// <summary>The first product is the common one, the rest turn up now and then.</summary>
        public Good[] Products;
        public Good Wanted;

        /// <summary>Crates of one product that fit on the dock.</summary>
        public int Capacity = 8;
        public float SecondsPerCrate = 3f;
    }

    /// <summary>
    /// A forest, mine or farm beside the line. Every product has its own queue, so the player picks
    /// what to load and the crate that has waited longest goes first. Tick: O(products). TryTake: O(1).
    /// </summary>
    public sealed class FreightStop
    {
        private readonly FreightSpec _spec;
        private readonly Random _random;
        private readonly RingQueue<Good>[] _crates;
        private float _nextCrateIn;

        public FreightStop(FreightSpec spec, Random random)
        {
            _spec = spec;
            _random = random;
            _crates = new RingQueue<Good>[spec.Products.Length];
            _nextCrateIn = spec.SecondsPerCrate;
            for (int p = 0; p < _crates.Length; p++)
            {
                _crates[p] = new RingQueue<Good>(spec.Capacity);
                int ready = p == 0 ? spec.Capacity * 3 / 4 : spec.Capacity / 4;
                for (int i = 0; i < ready; i++) _crates[p].Enqueue(spec.Products[p]);
            }
        }

        public string Name => _spec.Name;
        public int Line => _spec.Line;
        public float At => _spec.At;
        public Good Wanted => _spec.Wanted;
        public Good MainProduct => _spec.Products[0];
        public int ProductCount => _crates.Length;
        public int Capacity => _spec.Capacity;
        public Good Product(int product) => _spec.Products[product];
        public int Waiting(int product) => _crates[product].Count;

        /// <summary>Goes up whenever a crate comes or goes, so views know when to redraw.</summary>
        public int Version { get; private set; }

        /// <summary>At the source a crate costs half of what cities usually pay.</summary>
        public int LoadPrice(Good good) => Math.Max(1, good.BasePrice / 2);

        /// <summary>What the stop pays for a crate of the good it needs.</summary>
        public int UnloadPrice => _spec.Wanted.BasePrice * 3 / 2;

        public void Tick(float deltaTime)
        {
            _nextCrateIn -= deltaTime;
            if (_nextCrateIn > 0f) return;
            _nextCrateIn = _spec.SecondsPerCrate;
            int product = NextProduct();
            if (product < 0) return;
            _crates[product].Enqueue(_spec.Products[product]);
            Version++;
        }

        public bool TryTake(int product, out Good crate)
        {
            if (!_crates[product].TryDequeue(out crate)) return false;
            Version++;
            return true;
        }

        /// <summary>Crates in one queue are all the same good, so their number is enough.</summary>
        public int[] Save() => Array.ConvertAll(_crates, queue => queue.Count);

        public void Restore(int[] waiting)
        {
            for (int p = 0; p < _crates.Length; p++)
            {
                _crates[p].Clear();
                for (int i = 0; i < waiting[p] && i < _spec.Capacity; i++) _crates[p].Enqueue(_spec.Products[p]);
            }
            Version++;
        }

        /// <summary>Usually the common product, but never one whose place on the dock is full. -1: all full.</summary>
        private int NextProduct()
        {
            int first = _crates.Length == 1 || _random.NextDouble() < 0.7 ? 0 : 1 + _random.Next(_crates.Length - 1);
            for (int i = 0; i < _crates.Length; i++)
            {
                int product = (first + i) % _crates.Length;
                if (_crates[product].Count < _spec.Capacity) return product;
            }
            return -1;
        }
    }
}
