using System;
using System.Collections.Generic;

namespace KraftForm.Core
{
    /// <summary>One region of the village map (world units, distance d grows upward from the first level).</summary>
    public readonly struct MapZone
    {
        public readonly string Kind;
        public readonly double A, B;
        public MapZone(string kind, double a, double b) { Kind = kind; A = a; B = b; }
    }

    /// <summary>
    /// The level map of the HTML5 reference v9.1 (Map2) without drawing: the trail of level nodes, the regions in a
    /// random order per player (village first, then a shuffled bag that never repeats a region twice in a row, seeded
    /// from the player's seed), node states, the paper crane (waits on the level just cleared, flies 1.7 s to the next),
    /// the map buttons and the scroll with inertia. World: 400 units wide, y = -distance (up is negative).
    /// The game draws the regions and props with the art assets.
    /// </summary>
    public sealed class MapModel
    {
        public const double VW = 400, Step = 125, D0 = 150, Blend = 80;
        public const double FlySeconds = 1.7, ShrinkSeconds = 0.4, PopSeconds = 0.45, AutoTakeoffSeconds = 0.6, LandThenDelay = 0.45;

        /// <summary>Region order bag; the first region is always the village (Xóm Tre).</summary>
        public static readonly string[] Order = { "farm", "river", "pasture", "forest", "mountain", "village" };
        static readonly Dictionary<string, double[]> Lengths = new Dictionary<string, double[]>
        {
            { "village", new[] { 380.0, 460 } }, { "farm", new[] { 380.0, 460 } }, { "river", new[] { 330.0, 400 } },
            { "pasture", new[] { 380.0, 440 } }, { "forest", new[] { 380.0, 460 } }, { "mountain", new[] { 520.0, 600 } },
        };

        public int Total { get; private set; }
        public int Seed { get; private set; }
        public readonly List<MapZone> Zones = new List<MapZone>();
        public double TopD { get; private set; }
        /// <summary>Trees, houses, water, animals... generated right after the regions from the same stream.</summary>
        public readonly MapScenery Scenery = new MapScenery();

        public static double NodeX(int i) => 200 + 112 * Math.Sin(i * 0.95 + 0.3);
        public static double NodeD(int i) => D0 + i * Step;
        public static double NodeY(int i) => -NodeD(i);

        /// <summary>build(total, seed): the regions (the same random stream as the reference, so the same map).</summary>
        public void Build(int total, int seed)
        {
            Total = total; Seed = seed;
            Zones.Clear();
            var R = new Mulberry32(unchecked((int)Hash.Hash2(seed, 0x6d61)));
            TopD = NodeD(total - 1) + 700;
            double d = -260;
            var bag = new List<string>();
            string prev = "";
            while (d < TopD)
            {
                string id;
                if (Zones.Count == 0) id = "village";
                else
                {
                    if (bag.Count == 0) bag = Shuffled(Order, R);
                    int j = bag.FindIndex(k => k != prev);
                    if (j < 0) j = 0;
                    id = bag[j];
                    bag.RemoveAt(j);
                }
                var len = id == "village" && Zones.Count == 0 ? 690 : Rr(R, Lengths[id][0], Lengths[id][1]);
                Zones.Add(new MapZone(id, d, d + len));
                d += len;
                prev = id;
            }
            Scenery.Build(this, R);
        }

        static double Rr(Mulberry32 r, double a, double b) => a + r.Next() * (b - a);

        static List<string> Shuffled(string[] arr, Mulberry32 rng)
        {
            var a = new List<string>(arr);
            for (int i = a.Count - 1; i > 0; i--)
            {
                int j = (int)Math.Floor(rng.Next() * (i + 1));
                var t = a[i]; a[i] = a[j]; a[j] = t;
            }
            return a;
        }

        /// <summary>Index of the region at distance d (the last one past the top).</summary>
        public int ZoneIndex(double d)
        {
            for (int i = 0; i < Zones.Count; i++) if (d < Zones[i].B) return i;
            return Zones.Count - 1;
        }

        /// <summary>blendAt(d): the two regions mixed near a border and the mix (0 = first only).</summary>
        public void BlendAt(double d, out int a, out int b, out double t)
        {
            int i = ZoneIndex(d);
            var z = Zones[i];
            if (d > z.B - Blend && i + 1 < Zones.Count) { a = i; b = i + 1; t = Smooth(z.B - Blend, z.B + Blend, d); return; }
            if (d < z.A + Blend && i > 0) { a = i - 1; b = i; t = Smooth(z.A - Blend, z.A + Blend, d); return; }
            a = b = i; t = 0;
        }

        static double Smooth(double a, double b, double x)
        {
            double t = Math.Max(0, Math.Min(1, (x - a) / (b - a)));
            return t * t * (3 - 2 * t);
        }

        /// <summary>Catmull-Rom trail through the nodes, 16 points per segment (the reference's path).</summary>
        public void Trail(List<double> xs, List<double> ys)
        {
            xs.Clear(); ys.Clear();
            int n = Total + 2;
            double PX(int k) => k == 0 ? NodeX(0) : k == n - 1 ? NodeX(Total - 1) : NodeX(k - 1);
            double PY(int k) => k == 0 ? 40 : k == n - 1 ? NodeY(Total - 1) - 140 : NodeY(k - 1);
            for (int i = 0; i < n - 1; i++)
                for (int s = 0; s < 16; s++)
                {
                    int a = Math.Max(0, i - 1), c = i + 1, e = Math.Min(n - 1, i + 2);
                    double t = s / 16.0;
                    xs.Add(Cr(PX(a), PX(i), PX(c), PX(e), t));
                    ys.Add(Cr(PY(a), PY(i), PY(c), PY(e), t));
                }
        }

        static double Cr(double p0, double p1, double p2, double p3, double t)
        {
            double t2 = t * t, t3 = t2 * t;
            return 0.5 * (2 * p1 + (-p0 + p2) * t + (2 * p0 - 5 * p1 + 4 * p2 - p3) * t2 + (-p0 + 3 * p1 - 3 * p2 + p3) * t3);
        }

        // ---------- crane and node states ----------

        public enum NodeState { Locked, Done, Next }
        public enum ButtonPhase { Idle, Wait, Fly, Land }

        /// <summary>Waiting on the cleared level for the take-off (from, to), or -1.</summary>
        public int WaitFrom = -1, WaitTo = -1;
        public double WaitAutoAt = double.NaN;
        /// <summary>Flying (from, to) since FlyT0, or -1.</summary>
        public int FlyFrom = -1, FlyTo = -1;
        public double FlyT0;
        public bool FlyThenPlay;
        /// <summary>The node that just got the crane (grows to 1.5x with an overshoot) and when.</summary>
        public int PopNode = -1;
        public double PopT;
        public ButtonPhase Buttons { get; private set; } = ButtonPhase.Idle;

        /// <summary>render(flyFrom): open the map. After a first clear of <paramref name="flyFrom"/> the crane waits there and takes off by itself.</summary>
        public void Open(int unlocked, int flyFrom, double t)
        {
            WaitFrom = WaitTo = FlyFrom = FlyTo = PopNode = -1;
            WaitAutoAt = double.NaN;
            FlyThenPlay = false;
            int at = Math.Min(unlocked, Total - 1);
            if (flyFrom >= 0 && flyFrom + 1 < Total && flyFrom + 1 == at) { WaitFrom = flyFrom; WaitTo = at; WaitAutoAt = t + AutoTakeoffSeconds; }
            Buttons = WaitFrom >= 0 ? ButtonPhase.Wait : ButtonPhase.Idle;
        }

        /// <summary>go(then): if the crane is waiting, it flies first and the level starts after it lands. Returns true when it started a flight.</summary>
        public bool Go(double t)
        {
            if (FlyFrom >= 0) return true;
            if (WaitFrom < 0) return false;
            StartFly(t, true);
            return true;
        }

        void StartFly(double t, bool thenPlay)
        {
            FlyFrom = WaitFrom; FlyTo = WaitTo; FlyT0 = t; FlyThenPlay = thenPlay;
            WaitFrom = WaitTo = -1; WaitAutoAt = double.NaN;
            Buttons = ButtonPhase.Fly;
        }

        public enum Tick { None, TookOff, Landed }

        /// <summary>Advance the crane. Landed: the app plays the landing sound and, when FlyThenPlay, starts the level 0.45 s later.</summary>
        public Tick Update(double t)
        {
            if (WaitFrom >= 0 && !double.IsNaN(WaitAutoAt) && t >= WaitAutoAt && FlyFrom < 0) { StartFly(t, false); return Tick.TookOff; }
            if (FlyFrom >= 0 && (t - FlyT0) / FlySeconds >= 1)
            {
                PopNode = FlyTo; PopT = t;
                FlyFrom = FlyTo = -1;
                Buttons = ButtonPhase.Land;
                return Tick.Landed;
            }
            return Tick.None;
        }

        /// <summary>nodeState(i).</summary>
        public NodeState StateOf(int i, Func<int, bool> cleared, int unlocked, double t)
        {
            if (WaitFrom == i) return NodeState.Next;
            if (FlyFrom == i && t - FlyT0 < ShrinkSeconds) return NodeState.Next;
            if (cleared(i)) return NodeState.Done;
            return i == unlocked && FlyTo != i && WaitTo != i ? NodeState.Next : NodeState.Locked;
        }

        /// <summary>drawNode scale: 1x, current 1.5x (+ a small pulse), the old node shrinks at take-off, the new one pops on landing.</summary>
        public double ScaleOf(int i, NodeState st, double t, bool reduceMotion = false)
        {
            double sc = st == NodeState.Next ? 1.5 + (reduceMotion ? 0 : 0.04 * Math.Sin(t * 4)) : 1;
            if (FlyFrom == i) { double u = Math.Min(1, (t - FlyT0) / ShrinkSeconds); sc = 1.5 - 0.5 * (1 - Math.Pow(1 - u, 3)); }
            if (st == NodeState.Next && PopNode == i)
            {
                double u = Math.Min(1, (t - PopT) / PopSeconds), b = 1 + 2.7 * Math.Pow(u - 1, 3) + 1.7 * Math.Pow(u - 1, 2);
                sc = 1 + 0.5 * b;
            }
            return sc;
        }

        /// <summary>craneState(t): position, height above the ground, wing flap and facing.</summary>
        public void Crane(double t, int unlocked, out double x, out double y, out double h, out double flap, out bool right, out double e, bool reduceMotion = false)
        {
            if (FlyFrom >= 0)
            {
                double u = Math.Min(1, (t - FlyT0) / FlySeconds);
                e = u < .5 ? 4 * u * u * u : 1 - Math.Pow(-2 * u + 2, 3) / 2;
                double ax = NodeX(FlyFrom), ay = NodeY(FlyFrom), bx = NodeX(FlyTo), by = NodeY(FlyTo);
                x = ax + (bx - ax) * e; y = ay + (by - ay) * e;
                h = 26 + Math.Sin(Math.PI * e) * 55;
                flap = Math.Cos(t * 14);
                right = bx > ax;
                return;
            }
            e = 0;
            int at = WaitFrom >= 0 ? WaitFrom : Math.Min(unlocked, Total - 1), nx = Math.Min(at + 1, Total - 1);
            x = NodeX(at) - 4; y = NodeY(at);
            h = 28 + (reduceMotion ? 0 : Math.Sin(t * 2) * 3);
            flap = 0.55 + 0.45 * Math.Cos(t * 3);
            right = NodeX(nx) >= NodeX(at);
        }

        // ---------- scroll ----------

        public double Scroll, Vel, ViewH = 600;
        public double? GlideTo;

        public double CloudEdge => NodeY(Total - 1) - 70;
        public double MinScroll => CloudEdge - 330;
        public double MaxScroll => 40 - ViewH;
        public double FocusY(int i) => NodeY(Math.Max(0, Math.Min(i, Total - 1))) - ViewH * 0.62;

        public void Clamp()
        {
            if (Scroll < MinScroll) { Scroll = MinScroll; Vel = 0; }
            if (Scroll > MaxScroll) { Scroll = MaxScroll; Vel = 0; }
        }

        /// <summary>One animation frame (60 Hz steps as the reference's rAF): follow the flight, else inertia, else glide.</summary>
        public void StepScroll(double t, bool dragging)
        {
            if (FlyFrom >= 0)
            {
                Crane(t, 0, out _, out _, out _, out _, out _, out double e);
                double target = NodeY(FlyFrom) + (NodeY(FlyTo) - NodeY(FlyFrom)) * e - ViewH * 0.62;
                Scroll += (target - Scroll) * 0.25;
                Clamp();
            }
            else if (!dragging && Math.Abs(Vel) > 0.05) { Scroll += Vel; Vel *= 0.93; Clamp(); }
            else if (GlideTo != null)
            {
                Scroll += (GlideTo.Value - Scroll) * 0.15;
                if (Math.Abs(GlideTo.Value - Scroll) < 0.5) GlideTo = null;
                Clamp();
            }
        }

        /// <summary>The node under a world point (hit radius r * scale + 8), or -1.</summary>
        public int NodeAt(double x, double y, Func<int, bool> cleared, int unlocked, double t)
        {
            int found = -1;
            for (int i = 0; i < Total; i++)
            {
                double ny = NodeY(i);
                if (ny < y - 60 || ny > y + 60) continue;
                var st = StateOf(i, cleared, unlocked, t);
                double r = 15 * ScaleOf(i, st, t, true) + 8, dx = NodeX(i) - x, dy = ny - y;
                if (dx * dx + dy * dy < r * r) found = i;
            }
            return found;
        }
    }
}
