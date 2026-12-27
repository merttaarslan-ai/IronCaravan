using IronCaravan.Simulation;
using UnityEngine;

namespace IronCaravan.Runtime
{
    [CreateAssetMenu(menuName = "Iron Caravan/Good")]
    public sealed class GoodDefinition : ScriptableObject
    {
        [SerializeField] private string displayName;
        [SerializeField, Min(1)] private int basePrice = 10;
        [SerializeField, Min(1)] private int weight = 1;
        [SerializeField, Range(1, 5)] private int rarity = 1;
        [SerializeField, Tooltip("Colour of its crates.")] private Material crateMaterial;

        public string EnglishName => displayName;
        public Material CrateMaterial => crateMaterial;

        public Good ToGood(int id) => new Good(id, displayName, basePrice, weight, rarity);
    }
}
