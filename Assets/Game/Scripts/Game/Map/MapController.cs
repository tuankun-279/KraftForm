using System;
using System.Collections.Generic;
using KraftForm.Core;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace KraftForm.Game
{
    /// <summary>
    /// Runs the level map screen: the Core <see cref="MapModel"/> (regions, crane, scroll) placed onto the pooled items
    /// of <see cref="MapView"/>, the drag / inertia / wheel scroll, node taps and the Replay / Next buttons.
    /// Port of Map2.frame, render, go and the pointer handlers of the HTML5 reference v9.1.
    /// </summary>
    public sealed class MapController : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler, IScrollHandler
    {
        public MapView View;
        [Tooltip("Region fill by kind (village, farm, river, pasture, forest, mountain) until the region art is in.")]
        public Color[] ZoneTint = new Color[6];
        public Color DoneDot = Color.red, TodoDot = Color.gray;

        /// <summary>The player chose a level to play (after the crane landed when it was waiting).</summary>
        public event Action<int> PlayLevel;
        /// <summary>Next was tapped with every level cleared, or the cloud band: the app opens the batch screen.</summary>
        public event Action PlayNext;

        readonly MapModel _m = new MapModel();
        readonly List<double> _tx = new List<double>(), _ty = new List<double>();
        readonly List<MapNodeItem> _nodes = new List<MapNodeItem>();
        readonly List<Image> _zones = new List<Image>(), _dots = new List<Image>();
        Progress _p;
        int _replay = -1, _pendingStart = -1;
        double _startAt = double.NaN, _lastTitleB = -1;
        float _k = 1;
        bool _drag, _moved;
        float _dragStartY, _dragStartScroll, _lastY;
        double _lastT, _dragV;
        double _popBtnAt = double.NegativeInfinity;

        static double Now => Time.unscaledTimeAsDouble;
        static readonly string[] Kinds = { "village", "farm", "river", "pasture", "forest", "mountain" };

        void Awake()
        {
            View.Back.onClick.AddListener(() => { PlayLevel?.Invoke(-1); });
            View.Replay.Button.onClick.AddListener(() => { if (_replay >= 0) PlayLevel?.Invoke(_replay); });
            View.Next.Button.onClick.AddListener(OnNext);
            View.CloudButton.onClick.AddListener(() => { if (_p != null && _p.PendingBatch) PlayNext?.Invoke(); });
        }

        /// <summary>render(flyFrom): open the map on the current level, or with the crane waiting on the level just cleared.</summary>
        public void Open(Progress p, int flyFrom)
        {
            _p = p;
            int total = p.Batches.Count * Rules.Batch;
            if (_m.Total != total || _m.Seed != p.Seed) { _m.Build(total, p.Seed); _m.Trail(_tx, _ty); }
            Resize();
            _m.Vel = 0; _m.GlideTo = null;
            _m.Open(p.Unlocked, flyFrom, Now);
            int at = Math.Min(p.Unlocked, total - 1);
            _m.Scroll = _m.FocusY(_m.WaitFrom >= 0 ? _m.WaitFrom : at);
            _m.Clamp();
            View.Next.Label.text = p.PendingBatch ? Loc.T(KraftText.MakeBatch) : Loc.F(KraftText.NextN, p.NextPlayable() + 1);
            _replay = flyFrom >= 0 ? flyFrom : p.Unlocked - 1;
            View.Replay.Button.gameObject.SetActive(_replay >= 0);
            if (_replay >= 0) View.Replay.Label.text = Loc.F(KraftText.ReplayLast, _replay + 1);
            _pendingStart = -1; _startAt = double.NaN; _lastTitleB = -1;
            Layout();
        }

        void Resize()
        {
            var r = View.Viewport.rect;
            _k = Mathf.Max(0.01f, r.width / (float)MapModel.VW);
            _m.ViewH = r.height / _k;
        }

        void OnNext()
        {
            if (_p == null) return;
            if (_m.FlyFrom >= 0) return;
            if (_p.PendingBatch) { PlayNext?.Invoke(); return; }
            int next = _p.NextPlayable();
            if (_m.Go(Now)) { _pendingStart = next; Haptics.Play(Haptics.Kind.Tick); return; }
            PlayLevel?.Invoke(next);
        }

        void Update()
        {
            if (_p == null) return;
            double t = Now;
            Resize();
            switch (_m.Update(t))
            {
                case MapModel.Tick.TookOff: Haptics.Play(Haptics.Kind.Tick); break;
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

        // ---------- placing the pooled items ----------

        Vector2 Pos(double x, double y) => new Vector2((float)(x * _k), (float)(-(y - _m.Scroll) * _k));

        void Layout()
        {
            double t = Now, y0 = _m.Scroll, y1 = _m.Scroll + _m.ViewH;
            // regions (ground strips; region art replaces the flat tints)
            int zi = 0;
            for (int i = 0; i < _m.Zones.Count; i++)
            {
                var z = _m.Zones[i];
                double top = -z.B, bottom = -z.A;
                if (bottom < y0 - 10 || top > y1 + 10) continue;
                var img = Pooled(_zones, View.ZonePrefab, zi++);
                var rt = img.rectTransform;
                rt.anchoredPosition = Pos(0, top);
                rt.sizeDelta = new Vector2((float)(MapModel.VW * _k), (float)((bottom - top) * _k));
                img.color = ZoneTint[Mathf.Max(0, Array.IndexOf(Kinds, z.Kind))];
            }
            Hide(_zones, zi);
            // trail dots, red where already walked
            int di = 0;
            for (int i = 0; i < _tx.Count; i += 3)
            {
                if (_ty[i] < y0 - 10 || _ty[i] > y1 + 10) continue;
                var dot = Pooled(_dots, View.DotPrefab, di++);
                double seg = i / 16.0 - 1;
                bool done = seg < _p.Unlocked && seg >= 0;
                dot.rectTransform.anchoredPosition = Pos(_tx[i], _ty[i]);
                float s = (done ? 3.6f : 2.8f) * _k;
                dot.rectTransform.sizeDelta = new Vector2(s, s);
                dot.color = done ? DoneDot : TodoDot;
            }
            Hide(_dots, di);
            // nodes
            int ni = 0;
            for (int i = 0; i < _m.Total; i++)
            {
                double ny = MapModel.NodeY(i);
                if (ny < y0 - 40 || ny > y1 + 40) continue;
                var it = Pooled(_nodes, View.NodePrefab, ni++);
                var st = _m.StateOf(i, IsCleared, _p.Unlocked, t);
                float sc = (float)_m.ScaleOf(i, st, t);
                it.Rect.anchoredPosition = Pos(MapModel.NodeX(i), ny);
                it.Rect.localScale = Vector3.one * _k;   // the node item is laid out in world units
                it.Disc.localScale = Vector3.one * sc;
                it.Number.text = NumberText(i);
                it.Locked.gameObject.SetActive(st == MapModel.NodeState.Locked);
                it.Face.gameObject.SetActive(st != MapModel.NodeState.Locked);
                it.Rim.gameObject.SetActive(st != MapModel.NodeState.Locked);
                SetRole(it.Face, st == MapModel.NodeState.Next ? UiRole.Accent : UiRole.Surface);
                SetRole(it.Number, st == MapModel.NodeState.Next ? UiRole.OnAccent : st == MapModel.NodeState.Locked ? UiRole.TextMuted : UiRole.Text);
                bool best = st == MapModel.NodeState.Done && _p.Best.TryGetValue(Progress.KeyOf(i), out int ms);
                it.Best.SetActive(best);
                if (best) it.BestText.text = PlayController.Format(_p.Best[Progress.KeyOf(i)]);
                it.Flag.SetActive(i % 5 == 4);
                if (i % 5 == 4) SetRole(it.FlagCloth, st == MapModel.NodeState.Done ? UiRole.Accent : UiRole.Gold);
            }
            Hide(_nodes, ni);
            // crane
            _m.Crane(t, _p.Unlocked, out double cx, out double cy, out double h, out double flap, out bool right, out _);
            View.Crane.anchoredPosition = Pos(cx, cy - h);
            View.Crane.localScale = new Vector3((right ? -1 : 1) * _k * 0.56f, _k * 0.56f * (float)(0.75 + 0.25 * flap), 1);
            if (View.CraneArt != null) View.CraneArt.sprite = flap > 0.3 ? View.CraneUp : View.CraneDown;
            View.CraneShadow.anchoredPosition = Pos(cx + 4, cy + 2);
            View.CraneShadow.localScale = new Vector3((float)(13 - h * 0.08) * _k / 13f, (float)(4 - h * 0.02) * _k / 4f, 1);
            View.Crane.SetAsLastSibling();
            // clouds above the last generated level
            double edge = _m.CloudEdge;
            // paper clouds cover everything above the last level; the ribbon sits 60 units above the edge
            View.CloudBand.anchoredPosition = Pos(0, edge - 30);
            View.CloudBand.sizeDelta = new Vector2((float)(MapModel.VW * _k), (float)(Math.Max(0, (edge - 30) - (y0 - 10)) * _k));
            ((RectTransform)View.CloudNote.transform.parent).anchoredPosition = new Vector2(0, 30 * _k);
            View.CloudNote.text = _p.PendingBatch ? Loc.T(KraftText.CloudReady) : Loc.F(KraftText.CloudNote, _m.Total);
            View.CloudBand.SetAsLastSibling();
            // title follows the view; map buttons follow the crane
            double mid = _m.Scroll + _m.ViewH * 0.6;
            int lvi = Math.Max(0, Math.Min(_m.Total - 1, (int)Math.Round((-mid - MapModel.D0) / MapModel.Step))), b = lvi / Rules.Batch;
            if (b != _lastTitleB) { _lastTitleB = b; View.Title.text = Loc.T(KraftText.Batch) + " " + (b + 1) + " · " + Loc.F(KraftText.LevelsN, b * Rules.Batch + 1, b * Rules.Batch + Rules.Batch); }
            View.ReplayHot.alpha = Mathf.MoveTowards(View.ReplayHot.alpha, _m.Buttons == MapModel.ButtonPhase.Wait ? 1 : 0, Time.unscaledDeltaTime / 0.35f);
            View.NextHot.alpha = Mathf.MoveTowards(View.NextHot.alpha, _m.Buttons == MapModel.ButtonPhase.Idle || _m.Buttons == MapModel.ButtonPhase.Land ? 1 : 0, Time.unscaledDeltaTime / 0.35f);
            double pu = (t - _popBtnAt) / 0.45;
            float pop = pu >= 0 && pu < 1 ? (float)(pu < 0.4 ? 1 + 0.08 * (pu / 0.4) : 1.08 - 0.08 * ((pu - 0.4) / 0.6)) : 1;
            View.Next.Button.transform.localScale = Vector3.one * pop;
        }

        readonly Dictionary<int, string> _numbers = new Dictionary<int, string>();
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

        T Pooled<T>(List<T> pool, T prefab, int index) where T : Component
        {
            while (pool.Count <= index) pool.Add(Instantiate(prefab, View.Content));
            var it = pool[index];
            if (!it.gameObject.activeSelf) it.gameObject.SetActive(true);
            return it;
        }

        static void Hide<T>(List<T> pool, int from) where T : Component
        {
            for (int i = from; i < pool.Count; i++) if (pool[i].gameObject.activeSelf) pool[i].gameObject.SetActive(false);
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
                RectTransformUtility.ScreenPointToLocalPointInRectangle(View.Content, e.position, e.pressEventCamera, out var lp);
                double x = lp.x / _k, y = -lp.y / _k + _m.Scroll;
                int i = _m.NodeAt(x, y, IsCleared, _p.Unlocked, Now);
                if (i >= 0)
                {
                    var st = _m.StateOf(i, IsCleared, _p.Unlocked, Now);
                    if (_m.WaitFrom >= 0 && i == _m.WaitTo) { _m.Go(Now); _pendingStart = i; }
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
