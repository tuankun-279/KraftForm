using System.Collections.Generic;
using NUnit.Framework;
using StudioTemplate.Core;

namespace StudioTemplate.Tests
{
    public class CoreCollectionsTests
    {
        [TestCase(5)]
        [TestCase(40)]
        [TestCase(500)]
        public void StableSort_KeepsTheOrderOfEqualKeys(int n)
        {
            var list = new List<(int key, int index)>();
            var rng = new Mulberry32(n);
            for (int i = 0; i < n; i++) list.Add((rng.NextInt(4), i));
            StableSort.Sort(list, (a, b) => a.key - b.key);
            for (int i = 1; i < n; i++)
            {
                Assert.LessOrEqual(list[i - 1].key, list[i].key);
                if (list[i - 1].key == list[i].key) Assert.Less(list[i - 1].index, list[i].index, "equal keys swapped at " + i);
            }
        }

        [Test]
        public void OrderedSet_IteratesInInsertionOrder_LikeAJsSet()
        {
            var set = new OrderedSet<int>();
            foreach (int k in new[] { 57, 3, 99, 3, 12, 57, 0 }) set.Add(k);
            var seen = new List<int>();
            foreach (int k in set) seen.Add(k);
            CollectionAssert.AreEqual(new[] { 57, 3, 99, 12, 0 }, seen);
            Assert.IsTrue(set.Remove(99));
            Assert.IsFalse(set.Contains(99));
            Assert.AreEqual(12, set[2]);
        }
    }
}
