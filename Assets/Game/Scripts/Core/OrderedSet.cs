using System.Collections;
using System.Collections.Generic;

namespace StudioTemplate.Core
{
    /// <summary>
    /// A set that remembers insertion order, like a JS <c>Set</c>. C# <c>HashSet</c> gives no order guarantee, so a
    /// port that iterates a HashSet where the prototype iterated a Set can pick different cells, pieces or targets.
    /// Removal keeps the order of the remaining items (O(n)); prototypes rarely remove from hot sets.
    /// </summary>
    public sealed class OrderedSet<T> : IReadOnlyList<T>
    {
        readonly List<T> _items;
        readonly HashSet<T> _seen;

        public OrderedSet() { _items = new List<T>(); _seen = new HashSet<T>(); }
        public OrderedSet(int capacity) { _items = new List<T>(capacity); _seen = new HashSet<T>(); }

        public int Count => _items.Count;
        public T this[int index] => _items[index];

        /// <summary>Adds the item at the end. Returns false when it was already there (its place does not change).</summary>
        public bool Add(T item)
        {
            if (!_seen.Add(item)) return false;
            _items.Add(item);
            return true;
        }

        public bool Contains(T item) => _seen.Contains(item);

        public bool Remove(T item)
        {
            if (!_seen.Remove(item)) return false;
            _items.Remove(item);
            return true;
        }

        public void Clear() { _items.Clear(); _seen.Clear(); }

        /// <summary>Struct enumerator over the insertion order: no allocation in a foreach.</summary>
        public List<T>.Enumerator GetEnumerator() => _items.GetEnumerator();
        IEnumerator<T> IEnumerable<T>.GetEnumerator() => _items.GetEnumerator();
        IEnumerator IEnumerable.GetEnumerator() => _items.GetEnumerator();
    }
}
