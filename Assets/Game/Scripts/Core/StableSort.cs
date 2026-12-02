using System;
using System.Collections.Generic;

namespace StudioTemplate.Core
{
    /// <summary>
    /// A stable sort. JS <c>Array.prototype.sort</c> is stable (ES2019+); C# <c>List.Sort</c> and <c>Array.Sort</c>
    /// are not, so equal keys can come out in a different order and a ported generator then builds different levels.
    /// Use this wherever the prototype sorts with a comparator that can return 0. Insertion sort for short lists,
    /// merge sort above that; the buffer is reused between calls on the same thread.
    /// </summary>
    public static class StableSort
    {
        [ThreadStatic] static object _buffer;

        public static void Sort<T>(List<T> list, Comparison<T> compare)
        {
            if (list == null) throw new ArgumentNullException(nameof(list));
            if (compare == null) throw new ArgumentNullException(nameof(compare));
            int n = list.Count;
            if (n < 2) return;
            if (n <= 16) { Insertion(list, 0, n, compare); return; }
            var buf = _buffer as List<T>;
            if (buf == null) { buf = new List<T>(n); _buffer = buf; }
            buf.Clear();
            for (int i = 0; i < n; i++) buf.Add(default);
            MergeSort(list, buf, 0, n, compare);
            buf.Clear();
        }

        static void Insertion<T>(List<T> a, int lo, int hi, Comparison<T> compare)
        {
            for (int i = lo + 1; i < hi; i++)
            {
                T x = a[i];
                int j = i - 1;
                while (j >= lo && compare(a[j], x) > 0) { a[j + 1] = a[j]; j--; }
                a[j + 1] = x;
            }
        }

        static void MergeSort<T>(List<T> a, List<T> buf, int lo, int hi, Comparison<T> compare)
        {
            if (hi - lo <= 16) { Insertion(a, lo, hi, compare); return; }
            int mid = (lo + hi) >> 1;
            MergeSort(a, buf, lo, mid, compare);
            MergeSort(a, buf, mid, hi, compare);
            if (compare(a[mid - 1], a[mid]) <= 0) return;
            for (int i = lo; i < hi; i++) buf[i] = a[i];
            int l = lo, r = mid, k = lo;
            while (l < mid && r < hi) a[k++] = compare(buf[r], buf[l]) < 0 ? buf[r++] : buf[l++];
            while (l < mid) a[k++] = buf[l++];
            while (r < hi) a[k++] = buf[r++];
        }
    }
}
