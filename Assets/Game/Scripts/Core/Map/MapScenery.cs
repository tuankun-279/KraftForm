using System;
using System.Collections.Generic;

namespace KraftForm.Core
{
    /// <summary>A placed scenery object (tree, house, mountain...). World units, y = -distance; (X, Y) is its foot.</summary>
    public sealed class MapProp
    {
        public string Type;
        public double X, Y, R, S = 1;
        public bool Thatch, Chimney, Snow;
    }

    /// <summary>An animal; it sways sideways and turns around (phase <see cref="Ph"/>). Pen animals sway wider.</summary>
    public sealed class MapAnimal
    {
        public string Type;
        public double X, Y, Ph;
        public bool Flip, Pen;
    }

    public sealed class MapPaddy { public double X, Y, W, H; public bool Ripe; }
    public sealed class MapFence { public double X, Y, W, H; }
    public sealed class MapPatch { public double X, Y, Rx, Ry, L, Rot; }
    public sealed class MapFlower { public double X, Y; public int Colour; }

    /// <summary>A river or mountain stream: a polyline of half width <see cref="W"/>.</summary>
    public sealed class MapWater
    {
        public readonly List<double> Xs = new List<double>(), Ys = new List<double>();
        public double W, MinY, MaxY;
        public string Kind;
    }

    public sealed class MapPond
    {
        public double X, Y, Rx, Ry;
        public bool Lotus, Lake, HasStream;
        public double StreamX, StreamY;
    }

    /// <summary>A duck or boat drifting along a river: position u (0..1) plus speed per second and a side offset.</summary>
    public sealed class MapDrifter { public int Water; public double U, Sp, Off, Ph; }

    public readonly struct MapPuff
    {
        public readonly double X, Y, R;
        public MapPuff(double x, double y, double r) { X = x; Y = y; R = r; }
    }

    /// <summary>
    /// The scenery of the level map, generated like Map2.build() of the HTML5 reference v9.1 (index.html ~905-1000):
    /// water first, then each region's landmarks, then ground patches, filler trees, flowers and stray animals, all
    /// drawn from the same random stream right after the regions, in the same order, so a seed gives the same map.
    /// Pure data; the game draws it with the map art.
    /// </summary>
    public sealed class MapScenery
    {
        /// <summary>Flower colours of the reference, by index.</summary>
        public static readonly string[] FlowerColours = { "#f2c230", "#f6efe2", "#e58b8b", "#c9a0dc" };

        sealed class Kind
        {
            public double Dens, Flowers;
            public string[] Pool;
        }

        static readonly Dictionary<string, Kind> Kinds = new Dictionary<string, Kind>
        {
            { "village", new Kind { Dens = 0.45, Pool = new[] { "tree", "fruit", "bamboo", "bush" }, Flowers = 0.5 } },
            { "farm", new Kind { Dens = 0.18, Pool = new[] { "tree", "bush" }, Flowers = 0.15 } },
            { "river", new Kind { Dens = 0.35, Pool = new[] { "willow", "bush", "tree" }, Flowers = 0.4 } },
            { "pasture", new Kind { Dens = 0.3, Pool = new[] { "bush", "fruit", "tree" }, Flowers = 1 } },
            { "forest", new Kind { Dens = 0.9, Pool = new[] { "pine", "tree" }, Flowers = 0.2 } },
            { "mountain", new Kind { Dens = 0.5, Pool = new[] { "pine", "rock" }, Flowers = 0.35 } },
        };

        public readonly List<MapProp> Props = new List<MapProp>();
        public readonly List<MapAnimal> Animals = new List<MapAnimal>();
        public readonly List<MapPaddy> Paddies = new List<MapPaddy>();
        public readonly List<MapFence> Fences = new List<MapFence>();
        public readonly List<MapPatch> Patches = new List<MapPatch>();
        public readonly List<MapFlower> Flowers = new List<MapFlower>();
        public readonly List<MapWater> Waters = new List<MapWater>();
        public readonly List<MapPond> Ponds = new List<MapPond>();
        public readonly List<double> ReedX = new List<double>(), ReedY = new List<double>();
        public readonly List<MapDrifter> Ducks = new List<MapDrifter>(), Boats = new List<MapDrifter>();
        public readonly List<MapPuff> Puffs = new List<MapPuff>();

        // overlap buckets of 100 units: (x, y, r)
        readonly Dictionary<int, List<double[]>> _bucket = new Dictionary<int, List<double[]>>();
        readonly List<double> _px = new List<double>(), _py = new List<double>();
        MapModel _m;
        Mulberry32 _r;
        double _topD;

        const double VW = MapModel.VW;

        /// <summary>Generate the scenery of <paramref name="m"/> (its regions already built) from the stream <paramref name="rng"/>.</summary>
        public void Build(MapModel m, Mulberry32 rng)
        {
            _m = m; _r = rng; _topD = m.TopD;
            Props.Clear(); Animals.Clear(); Paddies.Clear(); Fences.Clear(); Patches.Clear(); Flowers.Clear();
            Waters.Clear(); Ponds.Clear(); ReedX.Clear(); ReedY.Clear(); Ducks.Clear(); Boats.Clear(); Puffs.Clear(); _bucket.Clear();
            m.Trail(_px, _py);
            for (int i = 0; i < _px.Count; i++) AddB(_px[i], _py[i], 21);
            for (int i = 0; i < m.Total; i++) AddB(MapModel.NodeX(i), MapModel.NodeY(i), 34);

            // water first, so everything else keeps clear of it
            foreach (var z in m.Zones)
            {
                double L = z.B - z.A;
                if (z.Kind == "river")
                {
                    double d0 = z.A + 70, d1 = z.B - 70, dir = R() < 0.5 ? 1 : -1;
                    var w = new MapWater { W = 21, Kind = "river" };
                    for (int j = 0; j <= 60; j++)
                    {
                        double u = j / 60.0;
                        w.Xs.Add(dir > 0 ? -50 + 500 * u : 450 - 500 * u);
                        w.Ys.Add(-(d0 + (d1 - d0) * u + 40 * Math.Sin(u * Math.PI * 2.2)));
                    }
                    AddWater(w);
                    int wi = Waters.Count - 1;
                    for (int k = 0; k < 4; k++)
                    {
                        var dk = new MapDrifter { Water = wi };
                        dk.U = R(); dk.Sp = Rr(0.004, 0.009); dk.Off = Rr(-9, 9); dk.Ph = Rr(0, 6);
                        Ducks.Add(dk);
                    }
                    var b = new MapDrifter { Water = wi };
                    b.U = R(); b.Sp = Rr(0.005, 0.008); b.Off = Rr(-5, 5);
                    Boats.Add(b);
                }
                if (z.Kind == "village" && R() < 0.8)
                {
                    double y = -(z.A + L * 0.5);
                    Ponds.Add(new MapPond { X = SideOfPath(y, 125), Y = y, Rx = 34, Ry = 21, Lotus = true });
                }
                if (z.Kind == "mountain")
                {
                    double y = -(z.A + L * 0.32), x = SideOfPath(y, 150);
                    var p = new MapPond { X = x, Y = y, Rx = 60, Ry = 32, Lake = true };
                    Ponds.Add(p);
                    var w = new MapWater { W = 5, Kind = "stream" };
                    for (int j = 0; j <= 30; j++)
                    {
                        double u = j / 30.0;
                        w.Xs.Add(x + (x < 200 ? -1 : 1) * u * 60 + 12 * Math.Sin(u * 7));
                        w.Ys.Add(y - 28 - u * L * 0.45);
                    }
                    AddWater(w);
                    p.HasStream = true; p.StreamX = w.Xs[0]; p.StreamY = w.Ys[0];
                }
            }

            // big landmarks of each region
            foreach (var z in m.Zones)
            {
                double L = z.B - z.A;
                switch (z.Kind)
                {
                    case "village":
                        for (int h = 0; h < 2; h++)
                        {
                            double f = h == 0 ? 0.28 : 0.76, y = -(z.A + L * f), off = Rr(95, 140), cx = SideOfPath(y, off);
                            if (!Free(cx, y, 26)) continue;
                            Put("banyan", cx, y, 26);
                            for (int j = 0; j < 4; j++)
                            {
                                double hx = cx + Math.Cos(j * 1.7 + h) * 60, hy = y + Math.Sin(j * 1.7 + h) * 42;
                                bool thatch = R() < 0.3; double s = Rr(0.9, 1.05); bool chimney = R() < 0.7;
                                var o = TryPut("house", hx, hy, 16, 21);
                                if (o != null) { o.Thatch = thatch; o.S = s; o.Chimney = chimney; }
                            }
                            TryPut("garden", cx, y + 50, 40, 15);
                            TryPut("hay", cx, y, 70, 9);
                            TryPut("well", cx, y, 60, 8);
                            for (int j = 0; j < 4; j++) { double ax = cx + Rr(-55, 55), ay = y + Rr(15, 60); AddAnimal("chicken", ax, ay); }
                            for (int j = 0; j < 3; j++) { double s = Rr(0.9, 1.15); var o = TryPut("bamboo", cx, y, 95, 11); if (o != null) o.S = s; }
                        }
                        break;
                    case "farm":
                    {
                        for (double dd = z.A + 40; dd < z.B - 40; dd += 31)
                            for (double x = 6; x < VW; x += 46)
                            {
                                double y = -dd + Rr(-3, 3);
                                if (R() < 0.3 || !Free(x, y, 20)) continue;
                                Paddies.Add(new MapPaddy { X = x, Y = y, W = 42, H = 27, Ripe = R() < 0.25 + (dd - z.A) / L * 0.5 });
                                AddB(x, y, 20);
                            }
                        var mine = Paddies.FindAll(p => -p.Y > z.A && -p.Y < z.B);
                        for (int k = 0; k < 4 && mine.Count > 0; k++)
                        {
                            var p = mine[(int)Math.Floor(R() * mine.Count)];
                            var a = new MapAnimal { Type = R() < 0.7 ? "buffalo" : "egret" };
                            a.X = p.X + Rr(-8, 8); a.Y = p.Y + Rr(-4, 6); a.Ph = Rr(0, 6); a.Flip = R() < 0.5;
                            Animals.Add(a);
                        }
                        for (int k = 0; k < 4; k++) { double hx = Rr(20, 380), hy = -Rr(z.A, z.B); TryPut("hay", hx, hy, 4, 9, 6); }
                        var hut = TryPut("hut", 200, -(z.A + L / 2), 170, 18);
                        if (hut != null) { hut.Thatch = true; hut.Chimney = false; }
                        break;
                    }
                    case "river":
                        foreach (var w in Waters)
                        {
                            if (w.Kind != "river" || !(-w.MaxY >= z.A - 10 && -w.MinY <= z.B + 10)) continue;
                            for (int j = 0; j < w.Xs.Count; j++)
                            {
                                if (j % 3 != 0) continue;
                                double x = w.Xs[j], y = w.Ys[j];
                                for (int sd = -1; sd <= 1; sd += 2)
                                {
                                    double ny = y + sd * (w.W + Rr(6, 14));
                                    if (R() < 0.45) { double rx = x + Rr(-6, 6); ReedX.Add(rx); ReedY.Add(ny - sd * 2); }
                                    if (R() < 0.35)
                                    {
                                        double wx = x + Rr(-4, 4), s = Rr(0.9, 1.15);
                                        var o = TryPut("willow", wx, ny + sd * 14, 4, 13, 4);
                                        if (o != null) o.S = s;
                                    }
                                }
                            }
                        }
                        break;
                    case "pasture":
                    {
                        for (int h = 0; h < 2; h++)
                        {
                            double y = -(z.A + L * (h == 0 ? 0.3 : 0.75)), cx = SideOfPath(y, 120), w = 96, hh = 62;
                            if (!Free(cx, y, 30)) continue;
                            Fences.Add(new MapFence { X = cx, Y = y, W = w, H = hh });
                            AddB(cx, y, 52);
                            for (int j = 0; j < 4; j++)
                            {
                                var a = new MapAnimal { Type = R() < 0.5 ? "cow" : "sheep", Pen = true };
                                a.X = cx + Rr(-w / 2 + 12, w / 2 - 12); a.Y = y + Rr(-hh / 2 + 12, hh / 2 - 6); a.Ph = Rr(0, 6); a.Flip = R() < 0.5;
                                Animals.Add(a);
                            }
                            TryPut("barn", cx + (cx < 200 ? 1 : -1) * 80, y - 20, 12, 22);
                        }
                        {
                            double y = -(z.A + L * 0.52), ox = PathX(y) < 200 ? PathX(y) + 70 : 30;
                            for (int a = 0; a < 4; a++)
                                for (int b = 0; b < 3; b++)
                                {
                                    double x = ox + a * 30, yy = y + b * 26 - 26;
                                    if (Free(x, yy, 11)) Put("fruit", x, yy, 11).S = 0.9;
                                }
                        }
                        break;
                    }
                    case "forest":
                        for (int k = 0; k < 500; k++)
                        {
                            double dd = Rr(z.A, z.B), x = Rr(-10, VW + 10), y = -dd;
                            if (Free(x, y, 10)) { string t = R() < 0.62 ? "pine" : "tree"; double s = Rr(0.85, 1.25); Put(t, x, y, 10).S = s; }
                        }
                        for (int k = 0; k < 40; k++)
                        {
                            double x = Rr(10, 390), y = -Rr(z.A + 30, z.B - 30);
                            if (R() < 0.35) { string t = R() < 0.5 ? "deer" : "rabbit"; AddAnimal(t, x, y); }
                            else if (Free(x, y, 4)) Put("mushroom", x, y, 4);
                        }
                        break;
                    case "mountain":
                        for (int k = 0; k < 120; k++)
                        {
                            double dd = Rr(z.A + L * 0.6, z.B - 20), x = Rr(-40, 440);
                            if (Free(x, -dd, 40)) { double s = Rr(0.9, 1.4); bool snow = R() < 0.5; var o = Put("mountain", x, -dd, 40); o.S = s; o.Snow = snow; }
                        }
                        for (int k = 0; k < 80; k++)
                        {
                            double x = Rr(-10, 410), y = -Rr(z.A, z.B);
                            if (R() < 0.2) TryPut("rock", x, y, 2, 8, 1);
                            else if (Free(x, y, 10)) { double s = Rr(0.8, 1.15); Put("pine", x, y, 10).S = s; }
                        }
                        for (int k = 0; k < 4; k++) { double ax = Rr(20, 380), ay = -Rr(z.A + 40, z.B - 40); AddAnimal("goat", ax, ay); }
                        break;
                }
            }

            // soft ground patches, filler trees and flowers matched to the region under them
            for (int k = 0; k < _topD / 40; k++)
            {
                var p = new MapPatch();
                p.X = Rr(-40, VW + 40); p.Y = -Rr(-60, _topD); p.Rx = Rr(50, 120); p.Ry = Rr(25, 55); p.L = R() < 0.5 ? 1.05 : 0.95; p.Rot = Rr(-0.4, 0.4);
                Patches.Add(p);
            }
            for (int k = 0; k < _topD * 0.6; k++)
            {
                double dd = Rr(-20, _topD - 40);
                var K = Kinds[KindAt(dd)];
                if (R() > K.Dens) continue;
                string type = K.Pool[(int)Math.Floor(R() * K.Pool.Length)];
                double r = type == "bush" ? 7 : 11, x = Rr(-10, VW + 10);
                if (Free(x, -dd, r)) { double s = Rr(0.85, 1.15); Put(type, x, -dd, r).S = s; }
            }
            for (int k = 0; k < _topD * 0.4; k++)
            {
                double dd = Rr(-20, _topD - 40);
                var K = Kinds[KindAt(dd)];   // the region draw comes before the flower draw, as in the reference
                if (R() > K.Flowers) continue;
                double x = Rr(0, VW);
                if (Free(x, -dd, 2)) Flowers.Add(new MapFlower { X = x, Y = -dd, Colour = (int)Math.Floor(R() * FlowerColours.Length) });
            }
            for (int k = 0; k < _topD / 300; k++)
            {
                double dd = Rr(0, _topD - 40);
                string z = KindAt(dd);
                if (z == "pasture" || z == "village")
                {
                    string t = R() < 0.5 ? "cow" : R() < 0.5 ? "sheep" : "goat";
                    double ax = Rr(20, 380);
                    AddAnimal(t, ax, -dd);
                }
            }
            // painter order (stable, like Array.prototype.sort)
            var sorted = new List<MapProp>(Props);
            Props.Clear();
            var idx = new List<int>(sorted.Count);
            for (int i = 0; i < sorted.Count; i++) idx.Add(i);
            idx.Sort((a, b) => { int c = sorted[a].Y.CompareTo(sorted[b].Y); return c != 0 ? c : a.CompareTo(b); });
            foreach (int i in idx) Props.Add(sorted[i]);
            // cloud puffs (their own stream, seed 7), relative to the cloud edge
            var r2 = new Mulberry32(7);
            for (int y = 0; y < 460; y += 34)
                for (int x = -20; x < VW + 40; x += 48)
                {
                    double px = x + r2.Next() * 26, py = -y - r2.Next() * 20, pr = 26 + r2.Next() * 18;
                    Puffs.Add(new MapPuff(px, py, pr));
                }
            _m = null; _r = null;
        }

        double R() => _r.Next();
        double Rr(double a, double b) => a + _r.Next() * (b - a);

        string KindAt(double dd)
        {
            _m.BlendAt(dd, out int a, out int b, out double t);
            return R() < t ? _m.Zones[b].Kind : _m.Zones[a].Kind;
        }

        static int Bk(double y) => (int)Math.Floor(y / 100);

        void AddB(double x, double y, double r)
        {
            int k = Bk(y);
            if (!_bucket.TryGetValue(k, out var list)) { list = new List<double[]>(); _bucket[k] = list; }
            list.Add(new[] { x, y, r });
        }

        void AddWater(MapWater w)
        {
            double lo = double.MaxValue, hi = double.MinValue;
            foreach (var y in w.Ys) { lo = Math.Min(lo, y); hi = Math.Max(hi, y); }
            w.MinY = lo; w.MaxY = hi;
            Waters.Add(w);
        }

        /// <summary>pathX(y): x of the trail point nearest in y (the first one on a tie).</summary>
        public double PathX(double y)
        {
            int best = 0;
            for (int i = 1; i < _py.Count; i++) if (Math.Abs(_py[i] - y) < Math.Abs(_py[best] - y)) best = i;
            return _px[best];
        }

        double SideOfPath(double y, double off)
        {
            double px = PathX(y);
            return px < 200 ? Math.Min(VW - 30, px + off) : Math.Max(30, px - off);
        }

        /// <summary>waterDist(x, y): distance to the nearest river bank or pond edge (negative inside).</summary>
        public double WaterDist(double x, double y)
        {
            double best = 1e9;
            foreach (var w in Waters)
            {
                if (y < w.MinY - 60 || y > w.MaxY + 60) continue;
                for (int j = 0; j < w.Xs.Count - 1; j++)
                {
                    double ax = w.Xs[j], ay = w.Ys[j], bx = w.Xs[j + 1], by = w.Ys[j + 1], vx = bx - ax, vy = by - ay;
                    double t = Math.Max(0, Math.Min(1, ((x - ax) * vx + (y - ay) * vy) / (vx * vx + vy * vy)));
                    best = Math.Min(best, Hypot(ax + vx * t - x, ay + vy * t - y) - w.W);
                }
            }
            foreach (var p in Ponds) best = Math.Min(best, (Hypot((x - p.X) / p.Rx, (y - p.Y) / p.Ry) - 1) * Math.Min(p.Rx, p.Ry));
            return best;
        }

        static double Hypot(double a, double b) => Math.Sqrt(a * a + b * b);

        bool Free(double x, double y, double r)
        {
            if (x < -30 || x > VW + 30 || y > -6 || -y > _topD - 40) return false;
            if (WaterDist(x, y) < 9 + r) return false;
            for (int k = Bk(y) - 1; k <= Bk(y) + 1; k++)
            {
                if (!_bucket.TryGetValue(k, out var list)) continue;
                foreach (var o in list)
                    if (Math.Abs(o[1] - y) < o[2] + r && Hypot(o[0] - x, o[1] - y) < o[2] + r) return false;
            }
            return true;
        }

        MapProp Put(string type, double x, double y, double r)
        {
            var o = new MapProp { Type = type, X = x, Y = y, R = r };
            AddB(x, y, r);
            Props.Add(o);
            return o;
        }

        MapProp TryPut(string type, double cx, double cy, double spread, double r, int tries = 14)
        {
            for (int t = 0; t < tries; t++)
            {
                double x = cx + Rr(-spread, spread), y = cy + Rr(-spread, spread) * 0.8;
                if (Free(x, y, r)) return Put(type, x, y, r);
            }
            return null;
        }

        void AddAnimal(string type, double x, double y)
        {
            if (!Free(x, y, 7)) return;
            var a = new MapAnimal { Type = type, X = x, Y = y };
            a.Ph = Rr(0, 6); a.Flip = R() < 0.5;
            Animals.Add(a);
            AddB(x, y, 7);
        }
    }
}
