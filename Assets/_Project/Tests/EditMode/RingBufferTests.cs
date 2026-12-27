using IronCaravan.Collections;
using NUnit.Framework;

namespace IronCaravan.Tests.EditMode
{
    public sealed class RingBufferTests
    {
        [Test]
        public void PushBack_WhenFull_DropsOldest_PopReturnsNewestFirst()
        {
            var b = new RingBuffer<int>(3);
            for (int i = 1; i <= 5; i++) b.PushBack(i);
            Assert.That(b.Count, Is.EqualTo(3));
            for (int expected = 5; expected >= 3; expected--)
            {
                Assert.That(b.TryPopBack(out int v), Is.True);
                Assert.That(v, Is.EqualTo(expected));
            }
            Assert.That(b.TryPopBack(out _), Is.False);
        }

        [Test]
        public void PushAfterPop_ContinuesFromThere()
        {
            var b = new RingBuffer<int>(3);
            for (int i = 1; i <= 4; i++) b.PushBack(i);
            b.TryPopBack(out _);
            b.PushBack(9);
            b.TryPopBack(out int x); b.TryPopBack(out int y); b.TryPopBack(out int z);
            Assert.That(new[] { x, y, z }, Is.EqualTo(new[] { 9, 3, 2 }));
        }
    }
}
