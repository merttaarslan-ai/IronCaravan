using System;
using IronCaravan.Collections;

namespace IronCaravan.Simulation
{
    public enum WorldEventKind { StormStart, StormEnd, PriceRigStart, PriceRigEnd }

    public sealed class WorldEvent
    {
        public readonly WorldEventKind Kind;

        /// <summary>A line for storms, a station for rigged prices.</summary>
        public readonly int Place;

        public WorldEvent(WorldEventKind kind, int place) { Kind = kind; Place = place; }
    }

    /// <summary>Events fire in time order. Schedule and fire: O(log n). An idle tick: O(1).</summary>
    public sealed class EventScheduler
    {
        private readonly MinHeap<WorldEvent, float> _events = new MinHeap<WorldEvent, float>(16);

        public event Action<WorldEvent> Fired;

        public int Pending => _events.Count;
        public void Schedule(WorldEvent worldEvent, float time) => _events.Push(worldEvent, time);

        /// <summary>The waiting events in time order. Empties the heap and fills it again: O(n log n).</summary>
        public (WorldEvent Event, float Time)[] Waiting()
        {
            var waiting = new (WorldEvent Event, float Time)[_events.Count];
            for (int i = 0; i < waiting.Length; i++) _events.TryPop(out waiting[i].Event, out waiting[i].Time);
            foreach ((WorldEvent worldEvent, float time) in waiting) Schedule(worldEvent, time);
            return waiting;
        }

        public void Tick(float now)
        {
            while (_events.TryPeek(out WorldEvent next, out float time) && time <= now)
            {
                _events.Pop();
                Fired?.Invoke(next);
            }
        }
    }
}
