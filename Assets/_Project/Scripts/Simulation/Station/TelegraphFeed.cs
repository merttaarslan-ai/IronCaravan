using System;
using IronCaravan.Collections;

namespace IronCaravan.Simulation
{
    /// <summary>Shows messages one by one, in the order they arrived.</summary>
    public sealed class TelegraphFeed
    {
        private const float SecondsPerMessage = 4f;

        private readonly RingQueue<string> _messages = new RingQueue<string>(8);
        private float _timeLeft;

        /// <summary>An empty string means the line went quiet.</summary>
        public event Action<string> Shown;

        public string Current { get; private set; } = "";

        public void Send(string message) => _messages.Enqueue(message);

        public void Tick(float deltaTime)
        {
            _timeLeft -= deltaTime;
            if (_timeLeft > 0f) return;
            if (_messages.TryDequeue(out string next)) _timeLeft = SecondsPerMessage;
            else if (Current.Length == 0) return;
            else next = "";
            Current = next;
            Shown?.Invoke(next);
        }
    }
}
