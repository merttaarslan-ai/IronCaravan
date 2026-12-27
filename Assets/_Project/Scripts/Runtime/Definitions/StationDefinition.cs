using UnityEngine;

namespace IronCaravan.Runtime
{
    [CreateAssetMenu(menuName = "Iron Caravan/Station")]
    public sealed class StationDefinition : ScriptableObject
    {
        [SerializeField] private string displayName;
        [SerializeField] private Vector2 mapPosition;
        [SerializeField, Tooltip("This city pays extra for it. May stay empty.")] private GoodDefinition wanted;

        [SerializeField, Tooltip("Who runs the station.")] private string keeperName;
        [SerializeField] private string keeperLine;
        [SerializeField] private Texture2D keeperFace;

        public string DisplayName => displayName;
        public string KeeperName => keeperName;
        public string KeeperLine => keeperLine;
        public Texture2D KeeperFace => keeperFace;
        public GoodDefinition Wanted => wanted;

        /// <summary>World X and Z, in metres.</summary>
        public Vector2 MapPosition => mapPosition;
    }
}
