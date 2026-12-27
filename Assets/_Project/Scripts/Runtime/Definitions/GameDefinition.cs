using IronCaravan.Simulation;
using UnityEngine;

namespace IronCaravan.Runtime
{
    /// <summary>The one asset the GameDirector needs: it points at all the others.</summary>
    [CreateAssetMenu(menuName = "Iron Caravan/Game")]
    public sealed class GameDefinition : ScriptableObject
    {
        [SerializeField] private WagonDefinition locomotive;
        [SerializeField] private WagonDefinition cargo;
        [SerializeField] private WagonDefinition armored;
        [SerializeField] private WagonDefinition passenger;
        [SerializeField] private GoodDefinition[] goods;
        [SerializeField] private StationDefinition[] stations;
        [SerializeField] private BanditWaveDefinition[] waves;
        [SerializeField, Tooltip("One \"English = Turkish\" on each line.")] private TextAsset turkish;
        [SerializeField, Min(1)] private float wagonSpacing = 5f;
        [SerializeField, Range(1, 5)] private int startCargoWagons = 2;
        [SerializeField, Min(0)] private int startGold = 300;
        [SerializeField, Min(1), Tooltip("Crates of each good a city has for sale on one visit.")] private int marketStock = 6;
        [SerializeField, Min(1), Tooltip("The robbery with this number ends the game.")] private int maxRobberies = 3;
        [SerializeField] private int seed = 1887;

        [Header("Canyon puzzle: S start, G goal, # rock, . empty")]
        [SerializeField] private string[] canyonRows;
        [SerializeField, Min(1)] private int canyonTrackLimit = 12;

        public WagonDefinition Locomotive => locomotive;
        public WagonDefinition Cargo => cargo;
        public WagonDefinition Armored => armored;
        public WagonDefinition Passenger => passenger;

        public WagonDefinition WagonOf(WagonKind kind) =>
            kind == WagonKind.Locomotive ? locomotive : kind == WagonKind.Cargo ? cargo : kind == WagonKind.Armored ? armored : passenger;

        public GoodDefinition[] Goods => goods;
        public StationDefinition[] Stations => stations;
        public BanditWaveDefinition[] Waves => waves;
        public string Turkish => turkish.text;

        public float WagonSpacing => wagonSpacing;
        public int StartCargoWagons => startCargoWagons;
        public int StartGold => startGold;
        public int MarketStock => marketStock;
        public int MaxRobberies => maxRobberies;
        public int Seed => seed;
        public string[] CanyonRows => canyonRows;
        public int CanyonTrackLimit => canyonTrackLimit;
    }
}
