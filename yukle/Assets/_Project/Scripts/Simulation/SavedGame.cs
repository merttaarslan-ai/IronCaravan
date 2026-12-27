using System;

namespace IronCaravan.Simulation
{
    /// <summary>
    /// Everything a game standing at a station needs to go on: plain numbers, no references.
    /// Goods, stations and lines are stored by index.
    /// </summary>
    [Serializable]
    public sealed class SavedGame
    {
        /// <summary>Raise it when the fields change, so an old file is not read the wrong way.</summary>
        public const int CurrentVersion = 3;

        [Serializable]
        public sealed class SavedWagon
        {
            public WagonKind Kind;
            public int Good; // -1: empty
            public int Units, Passengers, Fares;
            public int Level; // 0 in an older save: never upgraded
            public int SecondGood, SecondUnits;
        }

        [Serializable]
        public sealed class SavedEvent
        {
            public WorldEventKind Kind;
            public int Place;
            public float Time;
        }

        [Serializable]
        public sealed class SavedStop
        {
            public int[] Waiting;
        }

        public int Version;
        public int Gold, Station, Robberies;
        public float Clock;
        public bool CanyonOpen;
        public int[] CanyonTracks;
        public bool[] Connected, Rigged, Stormy;
        public int[] Prices; // station by station
        public int[] Stock; // the same way; an older save has none and starts full
        public SavedWagon[] Wagons; // without the locomotive, front to back
        public int EngineLevel;
        public SavedEvent[] Events;
        public SavedStop[] Stops;
        public bool BoughtHere;
        public int Learned; // bits of GuideStep; an older save simply shows the arrows once
    }
}
