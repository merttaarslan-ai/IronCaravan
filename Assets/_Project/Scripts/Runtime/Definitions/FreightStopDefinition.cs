using System;
using IronCaravan.Simulation;
using UnityEngine;

namespace IronCaravan.Runtime
{
    [CreateAssetMenu(menuName = "Iron Caravan/Freight Stop")]
    public sealed class FreightStopDefinition : ScriptableObject
    {
        [SerializeField] private string displayName;
        [SerializeField, Tooltip("The first one is common, the rest are rare.")] private GoodDefinition[] products;
        [SerializeField] private GoodDefinition wanted;
        [SerializeField, Range(1, 8), Tooltip("Crates of each product.")] private int capacity = 8;
        [SerializeField, Min(0.1f)] private float secondsPerCrate = 3f;

        /// <param name="all">The definitions behind <paramref name="goods"/>, in the same order.</param>
        public FreightSpec ToSpec(int line, float at, GoodDefinition[] all, Good[] goods) => new FreightSpec
        {
            Name = displayName, Line = line, At = at, Capacity = capacity, SecondsPerCrate = secondsPerCrate,
            Products = Array.ConvertAll(products, p => goods[Array.IndexOf(all, p)]),
            Wanted = goods[Array.IndexOf(all, wanted)]
        };
    }
}
