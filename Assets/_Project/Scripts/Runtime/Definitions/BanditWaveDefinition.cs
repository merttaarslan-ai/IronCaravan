using IronCaravan.Simulation;
using UnityEngine;

namespace IronCaravan.Runtime
{
    [CreateAssetMenu(menuName = "Iron Caravan/Bandit Wave")]
    public sealed class BanditWaveDefinition : ScriptableObject
    {
        [SerializeField, Range(0f, 1f)] private float lineProgress = 0.4f;
        [SerializeField, Range(1, BanditRaid.MaxBandits)] private int riders = 1;
        [SerializeField, Min(1)] private int minConnectedCities = 1;

        public WaveSpec ToSpec() => new WaveSpec
            { At = lineProgress, Riders = riders, MinConnectedCities = minConnectedCities };
    }
}
