using IronCaravan.Simulation;
using UnityEngine;

namespace IronCaravan.Runtime
{
    /// <summary>English or Turkish. Remembered on this computer, not in the saved game.</summary>
    public static class Language
    {
        private const string Key = "Turkish";

        public static bool IsTurkish => PlayerPrefs.GetInt(Key, 0) == 1;

        public static void Choose(bool turkish, GameDefinition game)
        {
            PlayerPrefs.SetInt(Key, turkish ? 1 : 0);
            Load(game);
        }

        /// <summary>Has to come before the first sentence of the game.</summary>
        public static void Load(GameDefinition game) => Phrases.Load(IsTurkish ? game.Turkish : null, "tr-TR");
    }
}
