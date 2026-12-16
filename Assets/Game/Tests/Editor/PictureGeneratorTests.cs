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
        public void NoRandomShapeLooksLikeAnEarlierOrAKnownPicture()
        {
            double most = 0;
            for (int i = 1; i <= Bulk; i++)
            {
                var a = PictureShapes.Get(i);
                for (int j = 1; j < i; j++)
                {
                    var b = PictureShapes.Get(j);
                    if (a.Mask >= 0 && b.Mask >= 0) continue;
                    double alike = PictureShapes.Alike(a, b);
                    most = Math.Max(most, alike);
                    Assert.Less(alike, PictureShapes.MaxAlike, "pictures " + j + " and " + i);
                }
            }
            UnityEngine.Debug.Log("Most alike pair with a random shape: " + most.ToString("0.00"));
        }

        [Test]
        public void KnownPicturesDifferAndAreUsedOnce()
        {
            var first = new Dictionary<int, int>();
            foreach (var p in _made)
                if (p.MaskIndex >= 0) { Assert.IsFalse(first.ContainsKey(p.MaskIndex), "picture " + p.Number); first[p.MaskIndex] = p.Number; }
            Assert.AreEqual(PictureMasks.All.Length, first.Count);
            Assert.That(first.Count, Is.GreaterThanOrEqualTo(40));
            foreach (var a in first)
                foreach (var b in first)
                    if (a.Key < b.Key)
                        Assert.Less(PictureShapes.Alike(PictureShapes.Get(a.Value), PictureShapes.Get(b.Value)), 0.85, PictureMasks.All[a.Key].Id + " and " + PictureMasks.All[b.Key].Id);
        }

        [Test]
        public void Alike_SeesThroughMovesAndMirrors()
        {
            PictureShapes.Shape Make(Func<int, int, int> mask)
            {
                var cells = new byte[100];
                for (int k = 0; k < 100; k++) cells[k] = (byte)mask(k / 10, k % 10);
                return PictureShapes.Of(cells);
            }
            int L(int r, int c) => c == 3 && r >= 2 && r < 7 ? CellMask.Full : r == 6 && c == 4 ? CellMask.TopLeft : 0;
            var a = Make(L);
            Assert.AreEqual(1, PictureShapes.Alike(a, a));
            Assert.AreEqual(1, PictureShapes.Alike(a, Make((r, c) => L(r - 1, c + 1))), 1e-9, "moved");
            int Flip(int m) => m == CellMask.TopLeft ? CellMask.TopRight : m;
            Assert.AreEqual(1, PictureShapes.Alike(a, Make((r, c) => Flip(L(r, 9 - c - 1)))), 1e-9, "mirrored");
            Assert.Less(PictureShapes.Alike(a, Make((r, c) => r == 5 ? CellMask.Full : 0)), 0.2);
        }

        [Test]
        public void PicturesGetBiggerSlowly()
        {
            double before = 0;
            for (int s = 0; s < 8; s++)
            {
                double pieces = 0;
                for (int i = 0; i < 10; i++) foreach (var part in _made[s * 10 + i].Parts) pieces += part.Pieces.Length / 10.0;
                Assert.Greater(pieces, before - 0.5, "set " + (s + 1));
                before = Math.Max(before, pieces);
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
            Assert.AreEqual(3, p.Parts[0].Pieces.Length);
            var seen = new HashSet<int>();
            int shared = 0;
            foreach (var pc in p.Parts[0].Pieces)
                for (int i = 0; i < pc.Count; i++) if (!seen.Add((pc.SolR + pc.Ys[i]) * p.Cols + pc.SolC + pc.Xs[i])) shared++;
            Assert.AreEqual(1, shared);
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
