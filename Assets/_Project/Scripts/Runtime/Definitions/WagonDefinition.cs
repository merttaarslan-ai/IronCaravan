using IronCaravan.Simulation;
using UnityEngine;

namespace IronCaravan.Runtime
{
    [CreateAssetMenu(menuName = "Iron Caravan/Wagon")]
    public sealed class WagonDefinition : ScriptableObject
    {
        [SerializeField] private string displayName;
        [SerializeField] private WagonKind kind;
        [SerializeField, Min(1)] private float mass = 12f;
        [SerializeField, Min(0)] private int capacity = 20;
        [SerializeField, Min(0)] private int price = 100;
        [SerializeField, Tooltip("Level 2, then level 3. Zero: this stays as it was.")] private WagonUpgrade[] upgrades;
        [SerializeField] private GameObject prefab;
        [SerializeField, Tooltip("One for each level, for the workshop.")] private Texture2D[] pictures;

        public string DisplayName => displayName;
        public WagonKind Kind => kind;
        public GameObject Prefab => prefab;
        public WagonUpgrade[] Upgrades => upgrades;

        /// <summary>How the wagon looks on a level, counted from 1.</summary>
        public Texture2D PictureOf(int level) => pictures[level - 1];

        /// <summary>Plain copy for the simulation, which must not know about Unity.</summary>
        public WagonSpec ToSpec() =>
            new WagonSpec { Kind = kind, Mass = mass, Capacity = capacity, Price = price, Upgrades = upgrades };
    }
}
