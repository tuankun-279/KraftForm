using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Text;
using KraftForm.Core;
using NUnit.Framework;

namespace KraftForm.Tests
{
    /// <summary>Bulk checks on generated pictures: nobody looks at each one, so these rules stand in for that.</summary>
    public class PictureGeneratorTests
    {
        const int Bulk = 300;
        PicturePuzzle[] _made;

        [OneTimeSetUp]
        public void Make()
        {
            PictureGenerator.Build(1);   // compile first, so the times below are the generator's own
            _made = new PicturePuzzle[Bulk];
            double total = 0, slowest = 0;
            for (int i = 0; i < Bulk; i++)
            {
                var w = Stopwatch.StartNew();
                _made[i] = PictureGenerator.Build(i + 1);
                double ms = w.Elapsed.TotalMilliseconds;
                total += ms; slowest = Math.Max(slowest, ms);
            }
            UnityEngine.Debug.Log("Generated " + Bulk + " pictures: average " + (total / Bulk).ToString("0.0") + " ms, slowest " + slowest.ToString("0.0") + " ms");
        }

        static string Text(PicturePuzzle p)
        {
            var sb = new StringBuilder().Append(p.MaskIndex).Append('|').Append(string.Join(",", p.PartColours)).Append('|').Append(string.Join(",", p.EyeCells));
            foreach (var part in p.Parts)
            {
                sb.Append('\n').Append(part.Id).Append(' ').Append(string.Join(",", part.Outline));
                foreach (var pc in part.Pieces)
                    sb.Append(' ').Append(pc.SolR).Append(',').Append(pc.SolC).Append(':').Append(string.Join(",", pc.Ys)).Append('/').Append(string.Join(",", pc.Xs)).Append('/').Append(string.Join(",", pc.Masks));
            }
            return sb.ToString();
        }

        [Test]
        public void TheSameNumberAlwaysGivesTheSamePicture()
        {
            for (int n = 1; n <= 40; n++) Assert.AreEqual(Text(_made[n - 1]), Text(PictureGenerator.Build(n)), "picture " + n);
        }

        [Test]
        public void PicturesAreDifferent()
        {
            var seen = new HashSet<string>();
            foreach (var p in _made)
            {
                var key = new StringBuilder();
                foreach (var part in p.Parts) key.Append(string.Join(",", part.Outline)).Append(';');
                Assert.IsTrue(seen.Add(key.ToString()), "picture " + p.Number + " repeats an earlier one");
            }
        }

        [Test]
        public void EveryPartHasExactlyOneSolution()
        {
            foreach (var p in _made)
                foreach (var part in p.Parts)
                {
                    Assert.IsNull(part.Problem(), part.Id);
                    Assert.AreEqual(1, PictureSolver.Count(part), part.Id);
                }
        }

        [Test]
        public void TheFallbackIsNeverNeededButIsFair()
        {
            foreach (var p in _made) Assert.IsFalse(p.IsFallback, "picture " + p.Number);
            var f = PictureGenerator.Fallback(7);
            Assert.IsNull(f.Parts[0].Problem());
            Assert.AreEqual(1, PictureSolver.Count(f.Parts[0]));
        }

        [Test]
        public void PartsAreConnectedSeparateAndTwoToFive()
        {
            foreach (var p in _made)
            {
                if (p.Number > 1) Assert.That(p.Parts.Length, Is.InRange(PictureGenerator.MinParts, PictureGenerator.MaxParts), "picture " + p.Number);
                var taken = new bool[p.Rows * p.Cols];
                foreach (var part in p.Parts)
                {
                    Assert.IsTrue(Connected(part.Outline, part.Rows, part.Cols), part.Id);
                    for (int k = 0; k < taken.Length; k++)
                    {
                        if (part.Outline[k] == 0) continue;
                        Assert.IsTrue(CellMask.IsValid(part.Outline[k]), part.Id);
                        Assert.IsFalse(taken[k], part.Id + " shares a cell with another part");
                        taken[k] = true;
                    }
                }
            }
        }

        [Test]
        public void EachPartTouchesTheDoneOnesInAnotherColour()
        {
            foreach (var p in _made)
                for (int i = 1; i < p.Parts.Length; i++)
                {
                    bool touches = false;
                    for (int j = 0; j < i; j++)
                    {
                        if (!Touch(p.Parts[i], p.Parts[j])) continue;
                        touches = true;
                        Assert.AreNotEqual(p.PartColours[j], p.PartColours[i], p.Parts[i].Id);
                    }
                    Assert.IsTrue(touches, p.Parts[i].Id);
                }
        }

        [Test]
        public void PiecesAreConnectedAndWithinTheLimits()
        {
            foreach (var p in _made)
                foreach (var part in p.Parts)
                    foreach (var pc in part.Pieces)
                    {
                        int area = 0;
                        var grid = new byte[pc.H * pc.W];
                        for (int i = 0; i < pc.Count; i++)
                        {
                            Assert.IsTrue(CellMask.IsValid(pc.Masks[i]), part.Id);
                            area += CellMask.Count(pc.Masks[i]);
                            grid[pc.Ys[i] * pc.W + pc.Xs[i]] = pc.Masks[i];
                        }
                        Assert.That(area, Is.InRange(PictureGenerator.MinPieceArea, PictureGenerator.MaxPieceArea), part.Id);
                        Assert.That(Math.Max(pc.H, pc.W), Is.LessThanOrEqualTo(PictureGenerator.MaxPieceSide), part.Id);
                        Assert.IsTrue(Connected(grid, pc.H, pc.W), part.Id);
                    }
        }

        [Test]
        public void TheFirstPictureTeachesOneSharedCell()
        {
            var p = _made[0];
            Assert.AreEqual(1, p.Parts.Length);
            Assert.That(p.Parts[0].Pieces.Length, Is.InRange(3, 4));
            var seen = new HashSet<int>();
            int shared = 0;
            foreach (var pc in p.Parts[0].Pieces)
                for (int i = 0; i < pc.Count; i++) if (!seen.Add((pc.SolR + pc.Ys[i]) * p.Cols + pc.SolC + pc.Xs[i])) shared++;
            Assert.AreEqual(1, shared);
        }

        [Test]
        public void EveryTenPicturesMixKnownAndRandomShapesWithoutARepeat()
        {
            for (int s = 0; s < Bulk / 10; s++)
            {
                var masks = new HashSet<int>();
                for (int i = 0; i < 10; i++)
                {
                    int m = _made[s * 10 + i].MaskIndex;
                    if (m >= 0) Assert.IsTrue(masks.Add(m), "set " + s);
                }
                Assert.AreEqual(5, masks.Count);
            }
        }

        [Test]
        public void EyesSitOnWholeCells()
        {
            foreach (var p in _made)
                foreach (int k in p.EyeCells)
                {
                    int m = 0;
                    foreach (var part in p.Parts) m |= part.Outline[k];
                    Assert.AreEqual(CellMask.Full, m, "picture " + p.Number);
                }
        }

        [Test]
        public void GeneratedPartsPlayThroughToTheEnd()
        {
            var s = new PictureSession();
            foreach (var p in _made)
                foreach (var part in p.Parts)
                {
                    s.Start(part);
                    for (int i = 0; i < part.Pieces.Length; i++) s.Place(i, part.Pieces[i].SolR, part.Pieces[i].SolC);
                    Assert.IsTrue(s.Finished, part.Id);
                }
        }

        static bool Connected(byte[] grid, int rows, int cols)
        {
            var seen = new HashSet<int>();
            var todo = new Stack<int>();
            void Visit(int k, int q) { if ((grid[k] >> q & 1) != 0 && seen.Add(k * 4 + q)) todo.Push(k * 4 + q); }
            int total = 0;
            foreach (byte m in grid) total += CellMask.Count(m);
            int first = Array.FindIndex(grid, m => m != 0), q0 = 0;
            while ((grid[first] >> q0 & 1) == 0) q0++;
            Visit(first, q0);
            while (todo.Count > 0)
            {
                int x = todo.Pop(), k = x / 4, q = x % 4;
                Visit(k, (q + 1) % 4); Visit(k, (q + 3) % 4);
                int r = k / cols + (q == 0 ? -1 : q == 2 ? 1 : 0), c = k % cols + (q == 1 ? 1 : q == 3 ? -1 : 0);
                if (r >= 0 && c >= 0 && r < rows && c < cols) Visit(r * cols + c, (q + 2) % 4);
            }
            return seen.Count == total;
        }

        static bool Touch(PictureLevel a, PictureLevel b)
        {
            bool Meet(int m, int o, int q) => (m >> q & 1) != 0 && (o >> ((q + 2) % 4) & 1) != 0;
            for (int r = 0; r < a.Rows; r++)
                for (int c = 0; c < a.Cols; c++)
                {
                    int k = r * a.Cols + c;
                    if (r + 1 < a.Rows && (Meet(a.Outline[k], b.Outline[k + a.Cols], 2) || Meet(b.Outline[k], a.Outline[k + a.Cols], 2))) return true;
                    if (c + 1 < a.Cols && (Meet(a.Outline[k], b.Outline[k + 1], 1) || Meet(b.Outline[k], a.Outline[k + 1], 1))) return true;
                }
            return false;
        }
    }
}
