using System;
using System.Collections.Generic;
using KraftForm.Core;
using KraftForm.UI;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace KraftForm.Game
{
    /// <summary>
    /// Runs the level map screen: the Core <see cref="MapModel"/> (regions, scenery, crane, scroll) drawn with the
    /// generated map art onto the layers of <see cref="MapView"/>, the drag / inertia / wheel scroll, node taps and the
    /// Replay / Next buttons. Port of Map2.frame, render, go and the pointer handlers of the HTML5 reference v9.1.
    /// <para>
    /// Everything under <see cref="MapView.Content"/> is laid out in world units (x 0..400, content y = -world y); the
    /// content is scaled to the viewport width and moved with the scroll. Ground, road and rivers are meshes built once
    /// per map; the rest are pooled sprites from one atlas: the flat layers are refilled when the view moves a bucket,
    /// the living ones (animals, smoke, ducks, boats, nodes, crane, clouds) every frame. No allocation per frame.
    /// </para>
    /// </summary>
    public sealed class MapController : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler, IScrollHandler
    {
        public MapView View;
        [Tooltip("Ground colour by region kind (village, farm, river, pasture, forest, mountain), as the reference's KINDS.")]
        public Color[] ZoneTint = new Color[6];
        public Color DoneDot = Color.red, TodoDot = Color.gray;
        [Tooltip("Paper of the cloud band over the levels not made yet.")]
        public Color CloudPaper = new Color(0.953f, 0.918f, 0.859f);

        /// <summary>The player chose a level to play (after the crane landed when it was waiting).</summary>
        public event Action<int> PlayLevel;
        /// <summary>Next was tapped with every level cleared, or the cloud band: the app opens the batch screen.</summary>
        public event Action PlayNext;
        /// <summary>Screen point of what was tapped for the last <see cref="PlayLevel"/> or <see cref="PlayNext"/> (the transition starts there).</summary>
        public Vector2 From { get; private set; }

        readonly MapModel _m = new MapModel();
        readonly List<double> _tx = new List<double>(), _ty = new List<double>();
        Progress _p;
        int _replay = -1, _pendingStart = -1;
        double _startAt = double.NaN, _lastTitleB = -1;
        float _k = 1;
        bool _drag, _moved;
        float _dragStartY, _dragStartScroll, _lastY;
        double _lastT, _dragV;
        double _popBtnAt = double.NegativeInfinity;
        int _bucket = int.MinValue;
        bool _built;

        static double Now => Time.unscaledTimeAsDouble;
        static readonly string[] Kinds = { "village", "farm", "river", "pasture", "forest", "mountain" };

        // ---------- art lookup, cached per map so the frame loop does no string work ----------

        /// <summary>Width in world units at scale 1 (the reference's drawing sizes); height follows the sprite.</summary>
        static readonly Dictionary<string, float> Widths = new Dictionary<string, float>
        {
            { "tree", 27 }, { "fruit", 27 }, { "bush", 22 }, { "willow", 30 }, { "pine", 26 }, { "bamboo", 30 },
            { "banyan", 76 }, { "house", 54 }, { "hut", 43 }, { "barn", 58 }, { "garden", 34 }, { "hay", 20 },
            { "well", 18 }, { "rock", 17 }, { "mushroom", 7 }, { "mountain", 124 },
            { "chicken", 9 }, { "egret", 8 }, { "rabbit", 8 }, { "sheep", 20 }, { "cow", 22 }, { "buffalo", 22 },
            { "deer", 18 }, { "goat", 15 },
        };

        readonly Dictionary<string, Sprite> _sprites = new Dictionary<string, Sprite>();
        readonly List<Sprite> _propSprite = new List<Sprite>(), _animalSprite = new List<Sprite>();
        readonly List<float> _propW = new List<float>(), _animalW = new List<float>();
        readonly List<int> _order = new List<int>();          // >= 0: prop index; < 0: ~animal index
        readonly List<double> _orderY = new List<double>();
        readonly List<int> _animalBy = new List<int>();
        readonly List<float> _plankX = new List<float>(), _plankY = new List<float>(), _plankA = new List<float>();
        readonly List<MapRibbon> _waters = new List<MapRibbon>();
        readonly Color[] _flowerColour = new Color[4];
        Sprite _patch, _paddyGreen, _paddyRipe, _fence, _flower, _lake, _lotus, _reeds, _plank, _dot, _smoke, _duck, _boat, _puff;

        Pool<Image> _patches, _paddies, _fences, _flowers, _ponds, _reedsP, _planks, _dots, _objects, _smokes, _drifters, _puffs;
        Pool<MapNodeItem> _nodes;
        Pool<MapBatchRibbon> _ribbons;

        readonly Dictionary<int, string> _numbers = new Dictionary<int, string>();
        readonly Dictionary<int, string> _batchLabels = new Dictionary<int, string>();
        readonly Dictionary<int, int> _bestMs = new Dictionary<int, int>();
        readonly Dictionary<int, string> _bestText = new Dictionary<int, string>();

        void Awake()
        {
            View.Back.onClick.AddListener(() => { FromButton(View.Back); PlayLevel?.Invoke(-1); });
            View.Replay.Button.onClick.AddListener(() => { if (_replay >= 0) { FromButton(View.Replay.Button); PlayLevel?.Invoke(_replay); } });
            View.Next.Button.onClick.AddListener(() => { FromButton(View.Next.Button); OnNext(); });
            View.CloudButton.onClick.AddListener(() => { if (_p != null && _p.PendingBatch) { FromButton(View.CloudButton); PlayNext?.Invoke(); } });

            if (View.Sprites != null) foreach (var s in View.Sprites) if (s != null) _sprites[s.name] = s;
            _patch = S("map_ground_patch"); _paddyGreen = S("map_paddy_green"); _paddyRipe = S("map_paddy_ripe");
            _fence = S("map_fence_pen"); _flower = S("map_flower"); _lake = S("map_lake"); _lotus = S("map_lotus_pond");
            _reeds = S("map_reeds"); _plank = S("map_plank"); _smoke = S("map_smoke"); _duck = S("map_duck");
            _boat = S("map_boat"); _puff = S("map_cloud_puff"); _dot = S("map_dot");
            for (int i = 0; i < 4; i++) ColorUtility.TryParseHtmlString(MapScenery.FlowerColours[i], out _flowerColour[i]);

            var mid = new Vector2(0.5f, 0.5f);
            var foot = new Vector2(0.5f, 0.06f);
            _patches = new Pool<Image>(View.SpritePrefab, View.PatchLayer, mid);
            _paddies = new Pool<Image>(View.SpritePrefab, View.PaddyLayer, mid);
            _fences = new Pool<Image>(View.SpritePrefab, View.FenceLayer, mid);
            _flowers = new Pool<Image>(View.SpritePrefab, View.FlowerLayer, mid);
            _ponds = new Pool<Image>(View.SpritePrefab, View.PondLayer, mid);
            _reedsP = new Pool<Image>(View.SpritePrefab, View.ReedLayer, foot);
            _planks = new Pool<Image>(View.SpritePrefab, View.PlankLayer, mid);
            _dots = new Pool<Image>(View.SpritePrefab, View.DotLayer, mid);
            _objects = new Pool<Image>(View.SpritePrefab, View.ObjectLayer, foot);
            _smokes = new Pool<Image>(View.SpritePrefab, View.SmokeLayer, mid);
            _drifters = new Pool<Image>(View.SpritePrefab, View.DrifterLayer, mid);
            _puffs = new Pool<Image>(View.SpritePrefab, View.PuffLayer, mid);
            _nodes = new Pool<MapNodeItem>(View.NodePrefab, View.NodeLayer, mid);
            _ribbons = new Pool<MapBatchRibbon>(View.RibbonPrefab, View.RibbonLayer, mid);
        }

        Sprite S(string name) => name != null && _sprites.TryGetValue(name, out var s) ? s : null;

        /// <summary>Replay works on this visit (the map was opened right after a clear).</summary>
        public bool ReplayEnabled => _replay >= 0;

        /// <summary>
        /// render(flyFrom): open the map on the current level, or with the crane waiting on the level just cleared.
        /// <paramref name="justCleared"/>: the level cleared right before this visit, or -1. Replay plays it only on that
        /// visit; on any later visit Replay stays in place but disabled and an old level is replayed from its node
        /// (owner, 2026-12-07). Session state only, nothing is saved.
        /// </summary>
        public void Open(Progress p, int flyFrom, int justCleared = -1)
        {
            _p = p;
            int total = p.TotalLevels;
            if (!_built || _m.Total != total || _m.Seed != p.Seed) BuildMap(total, p.Seed);
            Resize();
            _m.Vel = 0; _m.GlideTo = null;
            _m.Open(p.Unlocked, flyFrom, Now);
            int at = Math.Min(p.Unlocked, total - 1);
            _m.Scroll = _m.FocusY(_m.WaitFrom >= 0 ? _m.WaitFrom : at);
            _m.Clamp();
            View.Next.Label.text = p.PendingBatch ? Loc.T(KraftText.Upcoming) : Loc.T(KraftText.NextShort);
            _replay = justCleared >= 0 ? justCleared : flyFrom;
            int shown = _replay >= 0 ? _replay : p.Unlocked - 1;   // a later visit shows the last cleared level, disabled
            View.Replay.Button.gameObject.SetActive(shown >= 0);
            View.Replay.Button.interactable = _replay >= 0;
            if (shown >= 0) View.Replay.Label.text = Loc.T(KraftText.ReplayShort);   // owner: action only, no level number
            _pendingStart = -1; _startAt = double.NaN; _lastTitleB = -1;
            _batchLabels.Clear();   // the language may have changed
            _bucket = int.MinValue;
            Layout();
        }

        void BuildMap(int total, int seed)
        {
            _m.Build(total, seed);
            _m.Trail(_tx, _ty);
            _built = true;
            var sc = _m.Scenery;
            // per-object art, once
            _propSprite.Clear(); _propW.Clear();
            foreach (var o in sc.Props)
            {
                string type = o.Type;
                string name = type == "house" ? (o.Thatch ? "map_house_thatch" : "map_house")
                    : type == "hut" ? "map_house_thatch"
                    : type == "mountain" ? (o.Snow ? "map_mountain_snow" : "map_mountain")
                    : "map_" + type;
                _propSprite.Add(S(name));
                float w = Widths.TryGetValue(type, out var bw) ? bw : 20;
                _propW.Add(type == "hut" || type == "barn" ? w : w * (float)o.S);
            }
            _animalSprite.Clear(); _animalW.Clear(); _animalBy.Clear();
            for (int i = 0; i < sc.Animals.Count; i++)
            {
                var a = sc.Animals[i];
                _animalSprite.Add(S("map_" + a.Type));
                _animalW.Add(Widths.TryGetValue(a.Type, out var bw) ? bw : 10);
                _animalBy.Add(i);
            }
            // objects and animals drawn together, top to bottom (the reference sorts its draw list by y, stably,
            // objects before animals); props come sorted already
            StableSort.Sort(_animalBy, (a, b) => sc.Animals[a].Y.CompareTo(sc.Animals[b].Y));
            _order.Clear(); _orderY.Clear();
            int pi = 0, ai = 0;
            while (pi < sc.Props.Count || ai < _animalBy.Count)
            {
                if (ai >= _animalBy.Count || (pi < sc.Props.Count && sc.Props[pi].Y <= sc.Animals[_animalBy[ai]].Y))
                { _order.Add(pi); _orderY.Add(sc.Props[pi].Y); pi++; }
                else { _order.Add(~_animalBy[ai]); _orderY.Add(sc.Animals[_animalBy[ai]].Y); ai++; }
            }
            // planks where the road crosses water
            _plankX.Clear(); _plankY.Clear(); _plankA.Clear();
            for (int i = 0; i + 1 < _tx.Count; i += 2)
            {
                if (sc.WaterDist(_tx[i], _ty[i]) > 5) continue;
                _plankX.Add((float)_tx[i]); _plankY.Add((float)_ty[i]);
                _plankA.Add((float)(Math.Atan2(_ty[i + 1] - _ty[i], _tx[i + 1] - _tx[i]) * 180 / Math.PI));
            }
            // meshes
            if (View.Ground != null) View.Ground.Build(_m, ZoneTint, Kinds);
            if (View.Road != null) View.Road.Build(_tx, _ty, 10.5);
            while (_waters.Count < sc.Waters.Count) _waters.Add(Instantiate(View.WaterPrefab, View.WaterLayer));
            for (int i = 0; i < _waters.Count; i++)
            {
                bool on = i < sc.Waters.Count;
                _waters[i].gameObject.SetActive(on);
                if (on) _waters[i].Build(sc.Waters[i].Xs, sc.Waters[i].Ys, sc.Waters[i].W + 3);
            }
            _numbers.Clear();
        }

        void Resize()
        {
            var r = View.Viewport.rect;
            _k = Mathf.Max(0.01f, r.width / (float)MapModel.VW);
            _m.ViewH = r.height / _k;
        }

        void FromButton(Component b) => From = UiPoints.CentreOnScreen((RectTransform)b.transform);

        void OnNext()
        {
            if (_p == null) return;
            if (_m.FlyFrom >= 0) return;
            if (_p.PendingBatch) { PlayNext?.Invoke(); return; }
            int next = _p.NextPlayable();
            if (GoCrane()) { _pendingStart = next; Haptics.Play(Haptics.Kind.Tick); return; }
            PlayLevel?.Invoke(next);
        }

        /// <summary>The waiting crane takes off (a wing flutter when a new flight starts). True while it flies.</summary>
        bool GoCrane()
        {
            bool flying = _m.FlyFrom >= 0;
            bool go = _m.Go(Now);
            if (go && !flying) Sfx.Play(Sfx.Cue.Crane);
            return go;
        }

        void Update()
        {
            if (_p == null) return;
            double t = Now;
            Resize();
            if (InputGate.Blocked)
            {
                // a transition is running: the crane waits until the map is fully on screen (owner, 2026-12-07)
                if (_m.WaitFrom >= 0 && !double.IsNaN(_m.WaitAutoAt)) _m.WaitAutoAt = t + MapModel.AutoTakeoffSeconds;
                Layout();
                return;
            }
            switch (_m.Update(t))
            {
                case MapModel.Tick.TookOff: Haptics.Play(Haptics.Kind.Tick); Sfx.Play(Sfx.Cue.Crane); break;
                case MapModel.Tick.Landed:
                    Haptics.Play(Haptics.Kind.Tap);
                    _popBtnAt = t;
                    if (_pendingStart >= 0) _startAt = t + MapModel.LandThenDelay;
                    break;
            }
            if (!double.IsNaN(_startAt) && t >= _startAt) { int lv = _pendingStart; _startAt = double.NaN; _pendingStart = -1; PlayLevel?.Invoke(lv); return; }
            _m.StepScroll(t, _drag);
            Layout();
        }

        // ---------- drawing ----------

        static Vector2 Pos(double x, double y) => new Vector2((float)x, (float)-y);

        Color GroundAt(double d)
        {
            _m.BlendAt(d, out int a, out int b, out double t);
            return Color.Lerp(ZoneTint[Mathf.Max(0, Array.IndexOf(Kinds, _m.Zones[a].Kind))], ZoneTint[Mathf.Max(0, Array.IndexOf(Kinds, _m.Zones[b].Kind))], (float)t);
        }

        void Layout()
        {
            double t = Now, y0 = _m.Scroll, y1 = _m.Scroll + _m.ViewH;
            var content = View.Content;
            var scale = new Vector3(_k, _k, 1);
            if (content.localScale != scale) content.localScale = scale;
            content.anchoredPosition = new Vector2(0, (float)(_m.Scroll * _k));

            int bucket = (int)Math.Floor(y0 / 80);
            if (bucket != _bucket) { _bucket = bucket; LayoutFlat(y0 - 160, y1 + 160); }
            LayoutObjects(y0, y1, t);
            LayoutDrifters(y0, y1, t);
            LayoutNodes(y0, y1, t);
            LayoutCrane(t);
            LayoutClouds(y0, y1, t);

            // title follows the view; map buttons follow the crane
            double mid = _m.Scroll + _m.ViewH * 0.6;
            int lvi = Math.Max(0, Math.Min(_m.Total - 1, (int)Math.Round((-mid - MapModel.D0) / MapModel.Step))), b = _p.BatchOf(lvi);
            if (b != _lastTitleB) { _lastTitleB = b; int s0 = _p.BatchStart(b); View.Title.text = Loc.T(KraftText.Batch) + " " + (b + 1) + " · " + Loc.F(KraftText.LevelsN, s0 + 1, s0 + _p.BatchSize(b)); }
            View.ReplayHot.alpha = Mathf.MoveTowards(View.ReplayHot.alpha, _m.Buttons == MapModel.ButtonPhase.Wait ? 1 : 0, Time.unscaledDeltaTime / 0.35f);
            View.NextHot.alpha = Mathf.MoveTowards(View.NextHot.alpha, _m.Buttons == MapModel.ButtonPhase.Idle || _m.Buttons == MapModel.ButtonPhase.Land ? 1 : 0, Time.unscaledDeltaTime / 0.35f);
            double pu = (t - _popBtnAt) / 0.45;
            float pop = pu >= 0 && pu < 1 ? (float)(pu < 0.4 ? 1 + 0.08 * (pu / 0.4) : 1.08 - 0.08 * ((pu - 0.4) / 0.6)) : 1;
            View.Next.Button.transform.localScale = Vector3.one * pop;
        }

        /// <summary>Ground patches, paddies, pens, flowers, ponds, reeds, planks, trail dots and batch ribbons.</summary>
        void LayoutFlat(double y0, double y1)
        {
            var sc = _m.Scenery;
            _patches.Begin();
            foreach (var p in sc.Patches)
            {
                if (p.Y + p.Ry < y0 || p.Y - p.Ry > y1) continue;
                var c = GroundAt(-p.Y) * (float)p.L; c.a = 1;
                Put(_patches.Next(), _patch, p.X, p.Y, (float)(p.Rx * 2), (float)(p.Ry * 2), (float)(-p.Rot * 180 / Math.PI), c);
            }
            _patches.End();
            _paddies.Begin();
            foreach (var p in sc.Paddies)
                if (p.Y > y0 - 30 && p.Y < y1 + 30) Put(_paddies.Next(), p.Ripe ? _paddyRipe : _paddyGreen, p.X, p.Y, (float)p.W + 2, (float)p.H + 3, 0, Color.white);
            _paddies.End();
            _fences.Begin();
            foreach (var f in sc.Fences)
                if (f.Y > y0 - 60 && f.Y < y1 + 60) Put(_fences.Next(), _fence, f.X, f.Y - 2, (float)f.W + 4, (float)f.H + 8, 0, Color.white);
            _fences.End();
            _flowers.Begin();
            foreach (var f in sc.Flowers)
                if (f.Y > y0 && f.Y < y1) Put(_flowers.Next(), _flower, f.X, f.Y, 4, 4, 0, _flowerColour[f.Colour]);
            _flowers.End();
            _ponds.Begin();
            foreach (var p in sc.Ponds)
                if (p.Y + p.Ry >= y0 - 20 && p.Y - p.Ry <= y1 + 20) Put(_ponds.Next(), p.Lotus ? _lotus : _lake, p.X, p.Y, (float)(p.Rx + 6) * 2, (float)(p.Ry + 5) * 2, 0, Color.white);
            _ponds.End();
            _reedsP.Begin();
            for (int i = 0; i < sc.ReedX.Count; i++)
                if (sc.ReedY[i] > y0 - 10 && sc.ReedY[i] < y1 + 10) PutAspect(_reedsP.Next(), _reeds, sc.ReedX[i], sc.ReedY[i], 8, 1, Color.white);
            _reedsP.End();
            _planks.Begin();
            for (int i = 0; i < _plankX.Count; i++)
                if (_plankY[i] > y0 && _plankY[i] < y1) Put(_planks.Next(), _plank, _plankX[i], _plankY[i], 8, 25, -_plankA[i], Color.white);
            _planks.End();
            _dots.Begin();
            for (int i = 0; i < _tx.Count; i += 3)
            {
                if (_ty[i] < y0 || _ty[i] > y1) continue;
                double seg = i / 16.0 - 1;
                bool done = seg < _p.Unlocked && seg >= 0;
                float s = done ? 3.6f : 2.8f;
                Put(_dots.Next(), _dot, _tx[i], _ty[i], s, s, 0, done ? DoneDot : TodoDot);
            }
            _dots.End();
            _ribbons.Begin();
            for (int b = 1; _p.BatchStart(b) < _m.Total; b++)
            {
                int s0 = _p.BatchStart(b);
                double y = (MapModel.NodeY(s0) + MapModel.NodeY(s0 - 1)) / 2;
                if (y < y0 || y > y1) continue;
                var r = _ribbons.Next();
                r.Rect.anchoredPosition = Pos(MapModel.VW / 2, y);
                if (!_batchLabels.TryGetValue(b, out var s)) { s = Loc.T(KraftText.Batch) + " " + (b + 1); _batchLabels[b] = s; }
                if (r.Label.text != s) r.Label.text = s;
            }
            _ribbons.End();
        }

        /// <summary>Scenery objects and animals, top to bottom, with chimney smoke.</summary>
        void LayoutObjects(double y0, double y1, double t)
        {
            var sc = _m.Scenery;
            _objects.Begin(); _smokes.Begin();
            // first entry whose foot is below the top of the view
            int lo = 0, hi = _orderY.Count;
            while (lo < hi) { int mid = (lo + hi) >> 1; if (_orderY[mid] > y0 - 10) hi = mid; else lo = mid + 1; }
            for (int j = lo; j < _order.Count && _orderY[j] - 120 < y1; j++)
            {
                int code = _order[j];
                if (code >= 0)
                {
                    var o = sc.Props[code];
                    var im = _objects.Next();
                    float w = _propW[code];
                    PutAspect(im, _propSprite[code], o.X, o.Y + 1, w, 1, Color.white);
                    if (o.Chimney && (o.Type == "house" || o.Type == "hut")) Smoke(o, w, im.rectTransform.sizeDelta.y, t);
                }
                else
                {
                    int i = ~code;
                    var a = sc.Animals[i];
                    double ph = t * 0.22 + a.Ph;
                    double x = a.X + Math.Sin(ph) * (a.Pen ? 6 : 4);
                    float m = (a.Flip ? -1 : 1) * (Math.Cos(ph) > 0 ? 1 : -1);
                    PutAspect(_objects.Next(), _animalSprite[i], x, a.Y + 1, _animalW[i], m, Color.white);
                }
            }
            _objects.End(); _smokes.End();
        }

        void Smoke(MapProp o, float w, float h, double t)
        {
            // the chimney of the house art sits about a fifth of the width right of centre, near the top
            double x = o.X + w * 0.2, y = o.Y - h * 0.9;
            for (int j = 0; j < 3; j++)
            {
                double u = (t * 0.3 + j / 3.0 + o.X * 0.01) % 1;
                var c = new Color(1, 1, 1, (float)(0.5 * (1 - u)));
                float s = (float)(2.5 + u * 4) * 2;
                Put(_smokes.Next(), _smoke, x + u * 8 + Math.Sin(u * 6) * 2, y - u * 24, s, s * 0.8f, 0, c);
            }
        }

        /// <summary>Ducks and boats drifting along the rivers, and the boat circling each lake.</summary>
        void LayoutDrifters(double y0, double y1, double t)
        {
            var sc = _m.Scenery;
            _drifters.Begin();
            foreach (var d in sc.Ducks)
            {
                Along(sc.Waters[d.Water], (d.U + t * d.Sp) % 1, d.Off, out double x, out double y, out bool left);
                if (y > y0 - 10 && y < y1 + 10) PutAspect(_drifters.Next(), _duck, x, y, 9, left ? -1 : 1, Color.white);
            }
            foreach (var b in sc.Boats)
            {
                Along(sc.Waters[b.Water], (b.U + t * b.Sp) % 1, b.Off, out double x, out double y, out _);
                if (y > y0 - 20 && y < y1 + 20) PutAspect(_drifters.Next(), _boat, x, y, 20, 1, Color.white);
            }
            foreach (var p in sc.Ponds)
            {
                if (!p.Lake || p.Y < y0 - 40 || p.Y > y1 + 40) continue;
                double a = t * 0.15;
                PutAspect(_drifters.Next(), _boat, p.X + Math.Cos(a) * p.Rx * 0.5, p.Y + Math.Sin(a) * p.Ry * 0.4, 20, 1, Color.white);
            }
            _drifters.End();
        }

        static void Along(MapWater w, double u, double off, out double x, out double y, out bool left)
        {
            int n = w.Xs.Count - 1;
            if (n < 1) { x = n == 0 ? w.Xs[0] : 0; y = n == 0 ? w.Ys[0] : 0; left = false; return; }
            double f = Math.Max(0, Math.Min(n - 0.001, u * n));
            int j = (int)Math.Floor(f);
            double k = f - j, ax = w.Xs[j], ay = w.Ys[j], bx = w.Xs[j + 1], by = w.Ys[j + 1];
            double nx = -(by - ay), ny = bx - ax, l = Math.Sqrt(nx * nx + ny * ny);
            if (l < 1e-9) l = 1;
            x = ax + (bx - ax) * k + nx / l * off;
            y = ay + (by - ay) * k + ny / l * off;
            left = bx < ax;
        }

        void LayoutNodes(double y0, double y1, double t)
        {
            _nodes.Begin();
            for (int i = 0; i < _m.Total; i++)
            {
                double ny = MapModel.NodeY(i);
                if (ny < y0 - 40 || ny > y1 + 40) continue;
                var it = _nodes.Next();
                var st = _m.StateOf(i, IsCleared, _p.Unlocked, t);
                float sc = (float)_m.ScaleOf(i, st, t);
                it.Rect.anchoredPosition = Pos(MapModel.NodeX(i), ny);
                var s3 = new Vector3(sc, sc, 1);
                if (it.Disc.localScale != s3) it.Disc.localScale = s3;
                string num = NumberText(i);
                if (it.Number.text != num) it.Number.text = num;
                var face = st == MapModel.NodeState.Next ? View.NodeNext : st == MapModel.NodeState.Locked ? View.NodeLocked : View.NodeDone;
                if (it.Face.sprite != face) it.Face.sprite = face;
                it.Face.color = st == MapModel.NodeState.Locked ? new Color(0.965f, 0.937f, 0.886f, 0.75f) : Color.white;
                if (it.Shadow != null && it.Shadow.gameObject.activeSelf == (st == MapModel.NodeState.Locked)) it.Shadow.gameObject.SetActive(st != MapModel.NodeState.Locked);
                SetRole(it.Number, st == MapModel.NodeState.Next ? UiRole.OnAccent : st == MapModel.NodeState.Locked ? UiRole.TextMuted : UiRole.Text);
                bool best = st == MapModel.NodeState.Done && _p.Best.ContainsKey(Progress.KeyOf(i));
                if (it.Best.activeSelf != best) it.Best.SetActive(best);
                if (best)
                {
                    int bm = _p.Best[Progress.KeyOf(i)];
                    if (!_bestMs.TryGetValue(i, out int had) || had != bm) { _bestMs[i] = bm; _bestText[i] = PlayController.Format(bm); }
                    var bt = _bestText[i];
                    if (it.BestText.text != bt) it.BestText.text = bt;
                }
                bool gate = i % 5 == 4;
                if (it.Flag.activeSelf != gate) it.Flag.SetActive(gate);
                if (gate)
                {
                    var flag = st == MapModel.NodeState.Done ? View.FlagDone : View.FlagOpen;
                    if (it.FlagCloth.sprite != flag) it.FlagCloth.sprite = flag;
                    ((RectTransform)it.Flag.transform).anchoredPosition = new Vector2(12 * sc, 6 * sc);
                }
            }
            _nodes.End();
        }

        void LayoutCrane(double t)
        {
            _m.Crane(t, _p.Unlocked, out double cx, out double cy, out double h, out double flap, out bool right, out _);
            View.Crane.anchoredPosition = Pos(cx, cy - h);
            View.Crane.localScale = new Vector3((right ? -1 : 1) * 0.56f, 0.56f * (float)(0.75 + 0.25 * flap), 1);
            if (View.CraneArt != null)
            {
                var s = flap > 0.3 ? View.CraneUp : View.CraneDown;
                if (View.CraneArt.sprite != s) View.CraneArt.sprite = s;
            }
            View.CraneShadow.anchoredPosition = Pos(cx + 4, cy + 2);
            View.CraneShadow.localScale = new Vector3((float)(13 - h * 0.08) / 13f, (float)(4 - h * 0.02) / 4f, 1);
        }

        /// <summary>Paper clouds over the levels not made yet; the ribbon note sits 60 units above the edge.</summary>
        void LayoutClouds(double y0, double y1, double t)
        {
            double edge = _m.CloudEdge;
            View.CloudBand.anchoredPosition = Pos(0, edge - 30);
            View.CloudBand.sizeDelta = new Vector2((float)MapModel.VW, (float)Math.Max(0, (edge - 30) - (y0 - 10)));
            ((RectTransform)View.CloudNote.transform.parent).anchoredPosition = new Vector2(0, 30);
            var note = _p.PendingBatch ? Loc.T(KraftText.CloudReady) : CloudNoteText();
            if (View.CloudNote.text != note) View.CloudNote.text = note;
            _puffs.Begin();
            if (edge >= y0 - 40)
                foreach (var c in _m.Scenery.Puffs)
                {
                    double yy = c.Y + edge;
                    if (yy < y0 - 60 || yy > y1 + 60) continue;
                    double dx = Math.Sin(t * 0.3 + c.X) * 3;
                    // puffs live under the band, whose origin is its bottom-left corner at world y = edge - 30
                    PutAspect(_puffs.Next(), _puff, c.X + dx, c.Y + 30, (float)(c.R * 2.3), 1, Color.white);
                }
            _puffs.End();
        }

        int _cloudTotal = -1;
        string _cloudNote;
        string CloudNoteText()
        {
            if (_cloudTotal != _m.Total || _cloudNote == null) { _cloudTotal = _m.Total; _cloudNote = Loc.F(KraftText.CloudNote, _m.Total); }
            return _cloudNote;
        }

        // ---------- sprite placing (only touches what changed) ----------

        static void Put(Image im, Sprite s, double x, double y, float w, float h, float rot, Color c)
        {
            if (im.sprite != s) im.sprite = s;
            im.color = c;
            var rt = im.rectTransform;
            var p = new Vector2((float)x, (float)-y);
            if (rt.anchoredPosition != p) rt.anchoredPosition = p;
            var sz = new Vector2(w, h);
            if (rt.sizeDelta != sz) rt.sizeDelta = sz;
            var q = rot == 0 ? Quaternion.identity : Quaternion.Euler(0, 0, rot);
            if (rt.localRotation != q) rt.localRotation = q;
            if (rt.localScale != Vector3.one) rt.localScale = Vector3.one;
        }

        /// <summary>A sprite of width w (world units) with its own aspect, flipped when flip is negative.</summary>
        static void PutAspect(Image im, Sprite s, double x, double y, float w, float flip, Color c)
        {
            float h = s != null ? w * s.rect.height / Mathf.Max(1, s.rect.width) : w;
            Put(im, s, x, y, w, h, 0, c);
            var sc = new Vector3(flip < 0 ? -1 : 1, 1, 1);
            if (im.rectTransform.localScale != sc) im.rectTransform.localScale = sc;
        }

        string NumberText(int i)
        {
            if (!_numbers.TryGetValue(i, out var s)) { s = (i + 1).ToString(); _numbers[i] = s; }
            return s;
        }

        bool IsCleared(int i) => _p.Cleared.Contains(Progress.KeyOf(i));

        static void SetRole(Graphic g, UiRole role)
        {
            if (g == null) return;
            var tr = g.GetComponent<KraftForm.UI.ThemeRole>();
            if (tr == null || tr.Role == role) return;
            tr.Role = role;
            tr.Apply();
        }

        /// <summary>Items made on demand under one layer, in order, so their sibling order is the drawing order.</summary>
        sealed class Pool<T> where T : Component
        {
            readonly T _proto;
            readonly RectTransform _parent;
            readonly Vector2 _pivot;
            readonly List<T> _items = new List<T>();
            int _used;

            public Pool(T proto, RectTransform parent, Vector2 pivot) { _proto = proto; _parent = parent; _pivot = pivot; }

            public void Begin() => _used = 0;

            public T Next()
            {
                if (_used == _items.Count)
                {
                    var it = Instantiate(_proto, _parent);
                    var rt = (RectTransform)it.transform;
                    rt.anchorMin = rt.anchorMax = new Vector2(0, 1);
                    rt.pivot = _pivot;
                    _items.Add(it);
                }
                var item = _items[_used++];
                if (!item.gameObject.activeSelf) item.gameObject.SetActive(true);
                return item;
            }

            public void End()
            {
                for (int i = _used; i < _items.Count; i++) if (_items[i].gameObject.activeSelf) _items[i].gameObject.SetActive(false);
            }
        }

        // ---------- pointer: drag with inertia, wheel, tap on a node ----------

        public void OnPointerDown(PointerEventData e)
        {
            _m.GlideTo = null; _m.Vel = 0;
            _drag = true; _moved = false;
            _dragStartY = e.position.y; _dragStartScroll = (float)_m.Scroll; _lastY = e.position.y; _lastT = Now * 1000; _dragV = 0;
        }

        public void OnDrag(PointerEventData e)
        {
            if (!_drag || _m.FlyFrom >= 0) return;
            float scale = CanvasScale();
            float dy = -(e.position.y - _dragStartY) / scale;   // CSS-like y down
            if (Mathf.Abs(dy) > 6 * 3) _moved = true;
            _m.Scroll = _dragStartScroll - dy / _k;
            _m.Clamp();
            double now = Now * 1000, dt = Math.Max(1, now - _lastT);
            _dragV = 0.8 * _dragV + 0.2 * ((e.position.y - _lastY) / scale / _k) * (16 / dt);
            _lastY = e.position.y; _lastT = now;
        }

        public void OnPointerUp(PointerEventData e)
        {
            if (_drag && !_moved && _m.FlyFrom < 0)
            {
                // content space is world space (content y = -world y)
                RectTransformUtility.ScreenPointToLocalPointInRectangle(View.Content, e.position, e.pressEventCamera, out var lp);
                double x = lp.x, y = -lp.y;
                int i = _m.NodeAt(x, y, IsCleared, _p.Unlocked, Now);
                if (i >= 0)
                {
                    var st = _m.StateOf(i, IsCleared, _p.Unlocked, Now);
                    From = e.position;
                    if (_m.WaitFrom >= 0 && i == _m.WaitTo) { GoCrane(); _pendingStart = i; }
                    else if (st != MapModel.NodeState.Locked) PlayLevel?.Invoke(i);
                }
            }
            else if (_drag) _m.Vel = _dragV;
            _drag = false;
        }

        public void OnScroll(PointerEventData e)
        {
            if (_m.FlyFrom >= 0) return;
            _m.GlideTo = null;
            double deltaY = -e.scrollDelta.y * (Mathf.Abs(e.scrollDelta.y) <= 3 ? 100 : 100 / 120.0);
            _m.Vel = Math.Max(-40, Math.Min(40, _m.Vel + deltaY * 0.06 / _k));
        }

        float CanvasScale()
        {
            var c = View.Viewport.GetComponentInParent<Canvas>();
            return c != null ? c.rootCanvas.scaleFactor : 1f;
        }

        /// <summary>For tests and screenshots: the model behind the map.</summary>
        public MapModel Model => _m;
    }
}
