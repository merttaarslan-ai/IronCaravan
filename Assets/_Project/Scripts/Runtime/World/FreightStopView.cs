using IronCaravan.Simulation;
using UnityEngine;

namespace IronCaravan.Runtime
{
    /// <summary>A forest, mine or farm beside the line. Its dock has one row of crates for each product.</summary>
    public sealed class FreightStopView : MonoBehaviour
    {
        [SerializeField] private GameDirector director;
        [SerializeField] private FreightStopDefinition definition;
        [SerializeField] private LineView line;
        [SerializeField, Range(0f, 1f)] private float at = 0.5f;
        [SerializeField] private MeshRenderer[] crates;

        private FreightStop _stop;
        private int _shown = -1;

        public FreightStopDefinition Definition => definition;
        public LineView Line => line;
        public float At => at;

        /// <summary>Looked up at the first use, so it does not matter which view starts first.</summary>
        public FreightStop Stop => _stop ??= System.Array.Find(director.Session.FreightStops, s => director.Lines[s.Line] == line);

        private void Start() => _ = Stop;

        private void Update()
        {
            if (_stop.Version == _shown) return;
            _shown = _stop.Version;
            for (int i = 0; i < crates.Length; i++)
            {
                int product = i / _stop.Capacity;
                bool waiting = product < _stop.ProductCount && i % _stop.Capacity < _stop.Waiting(product);
                crates[i].enabled = waiting;
                if (waiting) crates[i].sharedMaterial = director.Definition.Goods[_stop.Product(product).Id].CrateMaterial;
            }
        }
    }
}
