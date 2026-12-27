using IronCaravan.Collections;
using NUnit.Framework;

namespace IronCaravan.Tests.EditMode
{
    public sealed class ArrayStackTests
    {
        [Test]
        public void TryPop_Empty_ReturnsFalse()
        {
            var s = new ArrayStack<int>();
            Assert.That(s.TryPop(out _), Is.False);
            Assert.That(s.TryPeek(out _), Is.False);
            Assert.That(s.Count, Is.Zero);
        }

        [Test]
        public void Pop_AfterGrowth_IsLastInFirstOut()
        {
            var s = new ArrayStack<int>(1);
            for (int i = 0; i < 100; i++) s.Push(i);
            for (int i = 99; i >= 0; i--)
            {
                Assert.That(s.TryPop(out int v), Is.True);
                Assert.That(v, Is.EqualTo(i));
            }
            Assert.That(s.Count, Is.Zero);
        }

        [Test]
        public void Clear_EmptiesAndStaysUsable()
        {
            var s = new ArrayStack<string>();
            s.Push("a"); s.Push("b");
            s.Clear();
            Assert.That(s.TryPeek(out _), Is.False);
            s.Push("c");
            Assert.That(s.TryPeek(out string top) && top == "c", Is.True);
        }
    }
}
