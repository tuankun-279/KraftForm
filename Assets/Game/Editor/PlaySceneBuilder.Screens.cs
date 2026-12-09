using KraftForm.Game;
using KraftForm.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace KraftForm.EditorTools
{
    // Screens of the UI prefab, laid out from the reference CSS (#home, #howto, #play, #batch). Sizes in CSS px.
    public static partial class PlaySceneBuilder
    {
        // ---------- Home ----------

        static HomeView BuildHome(Transform parent)
        {
            var screen = Screen(parent, "Home", 10);
            var view = screen.gameObject.AddComponent<HomeView>();
            view.Deco = BuildDeco(screen);
            view.Deco.transform.SetAsFirstSibling();   // behind the column (.deco z 0 < .screen z 1)
            var col = Column(screen);

            // bar: settings icon on the right
            var bar = Node("Bar", col);
            LE(bar, 44);
            HStack(bar, 10, 0, 0, 0, 0, TextAnchor.MiddleRight);
            view.Settings = IconBtn(bar, "Settings", "icon_settings");

            // hero: logo marks, title, PUZZLE, tagline
            var hero = Node("Hero", col);
            LE(hero, -1, 1);
            VStack(hero, 8, 0, 0, 0, 0, TextAnchor.MiddleCenter, false);
            var mark = Node("Mark", hero);
            LE(mark, 47 + 6, -1, 47);
            // the logo mark: three folded paper squares (generated art)
            var logo = Node("Logo", mark);
            Place(logo, new Vector2(0, 1), 0, 0, 47, 47);
            logo.pivot = new Vector2(0, 1);
            var limg = logo.gameObject.AddComponent<Image>();
            limg.sprite = Spr("logo_mark"); limg.preserveAspect = true; limg.raycastTarget = false;
            var title = Disp(Text(hero, "Title", UiRole.Text, 41.6f, FontStyles.Bold, "KraftForm", TextAlignmentOptions.Center, false, -0.03f));
            var sub = Text(hero, "Puzzle", UiRole.TextMuted, 12, FontStyles.Bold, "PUZZLE", TextAlignmentOptions.Center, false, 0.42f);
            var tag = Text(hero, "Tagline", UiRole.Tagline, 16, FontStyles.Normal, KraftText.Tagline, TextAlignmentOptions.Center, true);
            LE((RectTransform)tag.transform, -1, -1, 320);

            // stats
            var stats = Node("Stats", col);
            HStack(stats, 8, 0, 0, 0, 0, TextAnchor.MiddleCenter, true);
            view.LevelValue = Stat(stats, KraftText.Level);
            view.BatchValue = Stat(stats, KraftText.Batch);
            view.ClearedValue = Stat(stats, KraftText.Cleared);

            // the streak card (owner 2026-12-08: the streak replaces the daily card's place): this week's fan, the
            // streak, today's challenge state; tap opens the streak popup, the play button starts today's challenge
            var daily = Node("Daily", col);
            var dimg = Card(daily, 10);
            dimg.raycastTarget = true;
            view.Daily = daily.gameObject.AddComponent<Button>();
            view.Daily.targetGraphic = dimg;
            daily.gameObject.AddComponent<ButtonPress>();
            HStack(daily, 12, 14, 14, 16, 14, TextAnchor.MiddleLeft);
            var chip = daily.gameObject.AddComponent<StreakChip>();
            chip.Button = view.Daily;
            var fanBox = Node("FanBox", daily);
            LE(fanBox, 50, -1, 80);
            var fan = FanBox(fanBox, "Fan", 80, 50, 40, 46);
            fan.anchorMin = fan.anchorMax = new Vector2(0.5f, 0.5f);
            fan.anchoredPosition = new Vector2(0, -(46 - 25) * U);
            for (int i = 0; i < 7; i++) chip.Pleats[i] = Pleat(fan, i, 38, 7, 1.6f);
            Hub(fan, 9, 3);
            var left = Node("Left", daily);
            LE(left, -1, -1, -1, 1);
            VStack(left, 0, 0, 0, 0, 0, TextAnchor.MiddleLeft);
            view.DailyTag = Text(left, "Tag", UiRole.TextMuted, 12, FontStyles.Bold | FontStyles.UpperCase, KraftText.Daily, TextAlignmentOptions.Left, true, 0.08f);
            view.DailyTag.textWrappingMode = TextWrappingModes.NoWrap;   // one line: shrink in narrow cards and long languages
            view.DailyTag.enableAutoSizing = true; view.DailyTag.fontSizeMin = 9 * U; view.DailyTag.fontSizeMax = 12 * U;
            var count = Node("Count", left);
            HStack(count, 6, 0, 0, 0, 0, TextAnchor.MiddleLeft);
            chip.Value = Disp(Text(count, "Value", UiRole.Text, 28, FontStyles.Bold, "0", TextAlignmentOptions.Left));
            Text(count, "Days", UiRole.Text, 14, FontStyles.Bold, KraftText.StreakDays, TextAlignmentOptions.Left, true);
            view.DailyState = Text(left, "State", UiRole.TextMuted, 13, FontStyles.Normal, "-", TextAlignmentOptions.Left);
            view.StreakChip = chip;
            var go = Node("Go", daily);
            LE(go, 48, -1, 48);
            var gb = Btn(go, BtnKind.Primary, null);
            var gi = Node("Icon", go);
            Place(gi, new Vector2(0.5f, 0.5f), 1, 0, 20, 20);
            Paint(gi, UiRole.OnAccent, 1, false, "icon_play").preserveAspect = true;
            view.DailyPlay = gb.Button;
            view.DailyGo = go.gameObject;
            var done = Node("Done", daily);
            LE(done, 28, -1, 48);
            Paint(done, UiRole.Positive, 1, false, "icon_check").preserveAspect = true;
            view.DailyDoneMark = done.gameObject;
            var tape = Node("Tape", daily);
            tape.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            Place(tape, new Vector2(0.5f, 1), 0, 6, 56, 14);
            tape.localRotation = Quaternion.Euler(0, 0, 3);
            Paint(tape, UiRole.Accent, 0.65f, false, "kit_tape");
            // the daily card opens at level 7: the hand taps it once
            view.DailyHand = BuildPointerHand(daily, "UnlockHand", 40, 0);

            // main buttons
            var stack = Node("Buttons", col);
            VStack(stack, 10);
            var play = Node("Play", stack); LE(play, 55);
            view.Play = Btn(play, BtnKind.Primary, "Play Level 1", 17.6f, false);
            var levels = Node("Levels", stack); LE(levels, 48);
            view.Levels = Btn(levels, BtnKind.Normal, KraftText.Levels);
            var howto = Node("Howto", stack); LE(howto, 48);
            view.Howto = Btn(howto, BtnKind.Normal, KraftText.Howto);
            return view;
        }

        static TMP_Text Stat(Transform parent, string tag)
        {
            var card = Node(tag, parent);
            Card(card, 10);
            var eq = card.gameObject.AddComponent<LayoutElement>(); eq.preferredWidth = 1; eq.flexibleWidth = 1;   // three equal cards (flex: 1)
            VStack(card, 0, 6, 6, 8, 8, TextAnchor.MiddleCenter);
            Text(card, "Tag", UiRole.TextMuted, 12, FontStyles.Bold | FontStyles.UpperCase, tag, TextAlignmentOptions.Center, true, 0.08f);
            return Heavy(Text(card, "Value", UiRole.Text, 18.4f, FontStyles.Bold, "0"));
        }

        /// <summary>Paper cranes and folded sheets behind Home (.deco).</summary>
        static GameObject BuildDeco(RectTransform screen)
        {
            var deco = Node("Deco", screen);
            Stretch(deco);
            // sheet 1: right -40, top 46%, 140 x 140, rotate 18deg, paper / fold halves at 135deg, shadow 0 6 14
            var s1 = Node("Sheet1", deco);
            s1.anchorMin = s1.anchorMax = new Vector2(1, 0.54f); s1.pivot = new Vector2(0.5f, 0.5f);
            s1.sizeDelta = new Vector2(140 * U, 140 * U); s1.anchoredPosition = new Vector2(-30 * U, -70 * U);
            s1.localRotation = Quaternion.Euler(0, 0, -18);
            var s1img = Paint(s1, UiRole.Fold);
            DropShadow(s1img, 6, 0.9f);
            var s1h = Node("Paper", s1); Stretch(s1h); Paint(s1h, UiRole.Surface, 1, false, "kit_corner").rectTransform.localRotation = Quaternion.Euler(0, 0, 90);   // upper-left half
            s1.gameObject.AddComponent<CanvasGroup>().alpha = 0.9f;
            // sheet 2: left -50, bottom 60, 120 x 120, rotate -12deg, accent 22% / 12% at 45deg
            var s2 = Node("Sheet2", deco);
            s2.anchorMin = s2.anchorMax = new Vector2(0, 0); s2.pivot = new Vector2(0.5f, 0.5f);
            s2.sizeDelta = new Vector2(120 * U, 120 * U); s2.anchoredPosition = new Vector2(10 * U, 120 * U);
            s2.localRotation = Quaternion.Euler(0, 0, 12);
            Paint(s2, UiRole.Accent, 0.12f);
            var s2h = Node("Half", s2); Stretch(s2h);
            Paint(s2h, UiRole.Accent, 0.12f, false, "kit_corner").rectTransform.localRotation = Quaternion.Euler(0, 0, 180);
            // cranes
            var a = Crane(deco, "CraneA", 86, false);
            a.anchorMin = a.anchorMax = a.pivot = new Vector2(1, 1);
            a.anchoredPosition = new Vector2(-18 * U, -64 * U);
            a.localRotation = Quaternion.Euler(0, 0, 8);
            var b = Crane(deco, "CraneB", 44, false);
            b.anchorMin = b.anchorMax = b.pivot = new Vector2(0, 1);
            b.anchoredPosition = new Vector2(22 * U + 44 * U, -150 * U);
            b.localScale = new Vector3(-1, 1, 1);
            b.localRotation = Quaternion.Euler(0, 0, -6);
            b.gameObject.AddComponent<CanvasGroup>().alpha = 0.8f;
            return deco.gameObject;
        }

        // ---------- How to play ----------

        static HowtoView BuildHowto(Transform parent)
        {
            var screen = Screen(parent, "Howto", 12);
            var view = screen.gameObject.AddComponent<HowtoView>();
            var col = Column(screen);
            var bar = Node("Bar", col);
            LE(bar, 44);
            HStack(bar, 10, 0, 0, 0, 0, TextAnchor.MiddleLeft);
            view.Back = IconBtn(bar, "Back", "icon_back");
            var title = Heavy(Text(bar, "Title", UiRole.Text, 16, FontStyles.Bold, KraftText.Howto, TextAlignmentOptions.Center, true));
            LE((RectTransform)title.transform, -1, -1, -1, 1);
            var sp = Node("Spacer", bar); LE(sp, 44, -1, 42);
            var list = Node("List", col);
            VStack(list, 10);
            string[] texts = { KraftText.H1, KraftText.H2, KraftText.H3, KraftText.H4 };
            for (int i = 0; i < 4; i++) HowCard(list, i + 1, texts[i]);
            var spacer = Node("Spacer", col); LE(spacer, 0, 1);
            var ok = Node("Ok", col); LE(ok, 55);
            view.Ok = Btn(ok, BtnKind.Primary, KraftText.GotIt, 17.6f);
            return view;
        }

        static void HowCard(Transform parent, int kind, string text)
        {
            var card = Node("How" + kind, parent);
            Card(card, 10);
            HStack(card, 12, 14, 14, 14, 14, TextAnchor.MiddleLeft);
            var pic = Node("Picture", card);
            LE(pic, 76, -1, 76);
            Mini(pic, kind);
            var t = Text(card, "Text", UiRole.Text, 16, FontStyles.Normal, text, TextAlignmentOptions.Left, true);
            LE((RectTransform)t.transform, -1, -1, -1, 1);
        }

        /// <summary>miniSvg(kind): a 76 px board picture made of cells (viewBox 80, cells 12 px).</summary>
        static void Mini(RectTransform pic, int kind)
        {
            var bg = pic.gameObject.AddComponent<Image>();
            Kit(bg, Flat); bg.color = _theme.Board.Table; bg.raycastTarget = false;
            const float k = 76f / 80f;
            var pal = _theme.Board;
            int[][] hole = { new[] { 1, 1 }, new[] { 1, 2 }, new[] { 2, 1 }, new[] { 2, 2 }, new[] { 3, 1 }, new[] { 3, 2 }, new[] { 2, 3 } };
            void Cell(int r, int c, Color fill, Color? outline = null)
            {
                var rt = Node("Cell", pic);
                Place(rt, new Vector2(0, 1), (4 + c * 12) * k, -(4 + r * 12) * k, 11 * k, 11 * k);
                var img = rt.gameObject.AddComponent<Image>();
                Kit(img, Flat); img.color = fill; img.raycastTarget = false;
                if (outline != null) { var o = rt.gameObject.AddComponent<Outline>(); o.effectColor = outline.Value; o.effectDistance = new Vector2(1.2f, 1.2f); }
            }
            void Line(float x1, float y1, float x2, float y2)
            {
                var rt = Node("Stroke", pic);
                float dx = x2 - x1, dy = y2 - y1, len = Mathf.Sqrt(dx * dx + dy * dy);
                rt.anchorMin = rt.anchorMax = new Vector2(0, 1); rt.pivot = new Vector2(0, 0.5f);
                rt.anchoredPosition = new Vector2(x1 * k * U, -y1 * k * U);
                rt.sizeDelta = new Vector2(len * k * U, 2.5f * k * U);
                rt.localRotation = Quaternion.Euler(0, 0, -Mathf.Atan2(dy, dx) * Mathf.Rad2Deg);
                Paint(rt, UiRole.TextMuted, 1, false, "kit_bar");
            }
            if (kind == 1 || kind == 2)
                foreach (var h in hole) Cell(h[0], h[1], pal.Hole, pal.Outlines[1]);
            if (kind == 1)
            {
                foreach (var h in new[] { new[] { 1, 1 }, new[] { 2, 1 }, new[] { 3, 1 }, new[] { 1, 2 } }) Cell(h[0], h[1], pal.Piece(0));
                Line(56, 64, 44, 46);
            }
            if (kind == 2)
            {
                foreach (var h in new[] { new[] { 1, 1 }, new[] { 2, 1 }, new[] { 3, 1 } }) Cell(h[0], h[1], pal.Piece(1));
                var faded = pal.Piece(2); faded.a = 0.45f;
                foreach (var h in new[] { new[] { 2, 2 }, new[] { 3, 2 }, new[] { 2, 3 } }) Cell(h[0], h[1], faded);
                var ring = Node("Ring", pic);
                Place(ring, new Vector2(0, 1), (48 - 8.25f) * k, -(40 - 8.25f) * k, 16.5f * k, 16.5f * k);
                Paint(ring, UiRole.TextMuted, 1, false, "kit_ring");
            }
            if (kind == 3) foreach (var h in hole) Cell(h[0], h[1], pal.Targets[1]);
            if (kind == 4)
            {
                foreach (var h in new[] { new[] { 0, 0 }, new[] { 0, 1 }, new[] { 1, 0 }, new[] { 1, 1 } }) Cell(h[0], h[1], pal.Hole, pal.Outlines[0]);
                foreach (var h in new[] { new[] { 0, 3 }, new[] { 0, 4 }, new[] { 1, 3 }, new[] { 1, 4 }, new[] { 0, 5 } }) Cell(h[0], h[1], pal.Hole, pal.Outlines[1]);
                foreach (var h in new[] { new[] { 3, 0 }, new[] { 3, 1 }, new[] { 3, 2 }, new[] { 3, 3 }, new[] { 4, 1 }, new[] { 4, 2 }, new[] { 4, 3 }, new[] { 4, 4 } }) Cell(h[0], h[1], pal.Hole, pal.Outlines[2]);
            }
        }

        // ---------- Play ----------

        static PlayHud BuildPlay(Transform parent)
        {
            var screen = Screen(parent, "Play", 8);
            var hud = screen.gameObject.AddComponent<PlayHud>();
            var col = Column(screen);

            var bar = Node("Bar", col);
            LE(bar, 44);
            hud.Pause = IconBtn(bar, "Pause", "icon_pause");
            ((RectTransform)hud.Pause.transform).anchorMin = ((RectTransform)hud.Pause.transform).anchorMax = new Vector2(0, 0.5f);
            Place((RectTransform)hud.Pause.transform, new Vector2(0, 0.5f), 0, 0, 44, 44);
            var tm = Node("Timer", bar);
            Place(tm, new Vector2(0.5f, 0.5f), 0, 0, 200, 44);
            VStack(tm, 0, 0, 0, 0, 0, TextAnchor.MiddleCenter);
            hud.LevelLabel = Text(tm, "Level", UiRole.TextMuted, 12, FontStyles.Bold | FontStyles.UpperCase, "Level 1", TextAlignmentOptions.Center, false, 0.06f);
            hud.Timer = Heavy(Text(tm, "Clock", UiRole.Text, 27.2f, FontStyles.Bold, "Ready", TextAlignmentOptions.Center, false, -0.02f));
            var fps = Node("Fps", bar);
            Place(fps, new Vector2(1, 0.5f), 0, 0, 60, 30);
            hud.Fps = Label(fps, UiRole.TextMuted, 11, FontStyles.Normal, "60 fps", TextAlignmentOptions.Right);
            fps.gameObject.SetActive(false);

            var chips = Node("Chips", col);
            LE(chips, 43);
            HStack(chips, 6, 0, 0, 0, 0, TextAnchor.MiddleCenter, true);
            for (int ti = 0; ti < 3; ti++)
            {
                var chip = Node("Chip" + ti, chips);
                Paper(chip, UiRole.Surface, "paper_tile", CardSlice);
                DropShadow(chip.GetComponent<Image>());
                VStack(chip, 0, 8, 8, 6, 6, TextAnchor.MiddleCenter);
                var row = Node("Name", chip);
                HStack(row, 6, 0, 0, 0, 0, TextAnchor.MiddleCenter);
                var dia = Node("Diamond", row);
                var di = dia.gameObject.AddComponent<Image>();
                di.sprite = Spr("confetti_diamond");
                di.color = _theme.Board.Targets[ti]; di.raycastTarget = false;
                LE(dia, 11, -1, 11);
                hud.ChipName[ti] = Text(row, "Text", UiRole.Text, 12.5f, FontStyles.Bold, "Shape", TextAlignmentOptions.Center);
                var check = Node("Check", row);
                LE(check, 12, -1, 12);
                Paint(check, UiRole.Text, 1, false, "icon_check");
                hud.ChipCheck[ti] = check.gameObject;
                check.gameObject.SetActive(false);
                hud.ChipSub[ti] = Text(chip, "Sub", UiRole.TextMuted, 12, FontStyles.Normal, "2 pcs", TextAlignmentOptions.Center);
                var fold = Node("Done", chip);
                fold.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
                Stretch(fold);
                Paper(fold, UiRole.Fold, "paper_tile_flap", CardSlice);
                fold.SetSiblingIndex(0);   // under the name row, so the check mark stays whole
                hud.ChipDone[ti] = fold.gameObject;
                fold.gameObject.SetActive(false);
            }

            var stage = Node("Stage", col);
            LE(stage, -1, 1);
            hud.Stage = stage;
            var badge = Node("ZoomBadge", stage);
            Place(badge, new Vector2(0, 1), 6, -6, 38, 20);
            Paint(badge, UiRole.Text, 0.85f);
            var bt = Node("Text", badge); Stretch(bt);
            hud.ZoomText = Heavy(Label(bt, UiRole.Surface, 12, FontStyles.Bold, "1.5x"));
            hud.ZoomBadge = badge;
            badge.gameObject.SetActive(false);

            var hintBar = Node("HintBar", col);
            LE(hintBar, 48);
            var hint = Node("Hint", hintBar);
            Stretch(hint);
            var hb = Btn(hint, BtnKind.Normal, KraftText.Hint, 16, false);
            hud.Hint = hb.Button;
            hud.HintLabel = hb.Label;
            var hic = Node("Icon", hint);
            hic.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            Place(hic, new Vector2(0, 0.5f), 22, 0, 20, 20);
            hic.pivot = new Vector2(0, 0.5f);
            Paint(hic, UiRole.Text, 1, false, "icon_hint").preserveAspect = true;
            // the hint wallet (2026-12-08): the count on the right, like the zoom badge; with none left and an ad
            // allowed, the kit's play icon (watch a video) takes the number's place
            var hcb = Node("Count", hint);
            hcb.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            Place(hcb, new Vector2(1, 0.5f), -14, 0, 30, 22);
            hcb.pivot = new Vector2(1, 0.5f);
            Paint(hcb, UiRole.Text, 0.85f);
            var hct = Node("Text", hcb); Stretch(hct);
            hud.HintCount = Heavy(Label(hct, UiRole.Surface, 13, FontStyles.Bold, "3"));
            var had = Node("Ad", hcb);
            Place(had, new Vector2(0.5f, 0.5f), 0, 0, 14, 14);
            Paint(had, UiRole.Surface, 1, false, "icon_play").preserveAspect = true;
            had.gameObject.SetActive(false);
            hud.HintCountBadge = hcb.gameObject;
            hud.HintAdIcon = had.gameObject;
            // the hint unlocks at level 6: the hand taps it once (the level-1 guide has no ribbon or text any more)
            hud.HintHand = BuildPointerHand(hint, "UnlockHand", 70, 0);
            return hud;
        }

        /// <summary>
        /// The "look here" hand of a feature unlock: the level-1 guide's paper hand (finger and palm from the kit's
        /// rounded sheet with an ink edge, like BoardView.HandPart) and the kit ring, in theme colours. It points down
        /// at its parent's centre moved by (x, y) CSS px, from above, leaning like the board hand. Hidden at start.
        /// </summary>
        static PointerHand BuildPointerHand(Transform parent, string name, float x, float y)
        {
            var root = Node(name, parent);
            root.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            Place(root, new Vector2(0.5f, 0.5f), x, y, 0, 0);
            var ph = root.gameObject.AddComponent<PointerHand>();

            var ring = Node("Ring", root);
            Place(ring, new Vector2(0.5f, 0.5f), 0, 0, 28, 28);
            Paint(ring, UiRole.Text, 0.6f, false, "kit_ring");
            ph.Ring = ring;
            ph.RingGroup = ring.gameObject.AddComponent<CanvasGroup>();
            ph.RingGroup.blocksRaycasts = false; ph.RingGroup.interactable = false;

            const float travel = 8;   // CSS px
            var hand = Node("Hand", root);
            hand.anchorMin = hand.anchorMax = new Vector2(0.5f, 0.5f);
            hand.pivot = new Vector2(0.5f, 1);   // the fingertip
            hand.sizeDelta = new Vector2(26 * U, 38 * U);
            hand.localRotation = Quaternion.Euler(0, 0, 160);   // pointing down, leaning like the board hand
            hand.anchoredPosition = -(Vector2)(hand.localRotation * Vector3.up) * (travel * U);
            HandPart(hand, "Finger", 0, 0, 12, 22);
            HandPart(hand, "Palm", 1, -16, 26, 22);
            ph.Hand = hand;
            ph.Travel = travel * U;
            root.gameObject.SetActive(false);
            return ph;
        }

        static void HandPart(RectTransform hand, string name, float x, float y, float w, float h)
        {
            var part = Node(name, hand);
            Place(part, new Vector2(0.5f, 1), x, y, w, h);
            Paint(part, UiRole.Surface, 1, false, "kit_round");
            var edge = Node("Edge", part);
            Stretch(edge);
            Paint(edge, UiRole.Text, 1, false, "kit_round_line");
        }

        // ---------- Batch complete ----------

        static BatchView BuildBatchScreen(Transform parent)
        {
            var screen = Screen(parent, "Batch", 12);
            var view = screen.gameObject.AddComponent<BatchView>();
            var col = Column(screen);
            var bar = Node("Bar", col); LE(bar, 44);
            view.Title = Heavy(Label(bar, UiRole.Text, 16, FontStyles.Bold, "Batch 1 done!"));
            var sp1 = Node("Spacer", col); LE(sp1, 0, 1);
            var rows = Node("Rows", col);
            Card(rows, 10);
            VStack(rows, 8, 14, 14, 14, 14);
            view.TotalValue = Row(rows, KraftText.TotalTime);
            view.MedianValue = Row(rows, KraftText.Median);
            view.GiveUpsValue = Row(rows, KraftText.GiveUps);
            var next = Node("Next", col);
            Card(next, 10);
            VStack(next, 10, 14, 14, 14, 14, TextAnchor.UpperLeft);
            Text(next, "Tag", UiRole.TextMuted, 12, FontStyles.Bold | FontStyles.UpperCase, KraftText.NextBatch, TextAlignmentOptions.Left, true, 0.12f);
            view.Verdict = Disp(Text(next, "Verdict", UiRole.Text, 23.2f, FontStyles.Bold, "20 new levels", TextAlignmentOptions.Left));
            view.Why = Text(next, "Why", UiRole.TextMuted, 16, FontStyles.Normal, "-", TextAlignmentOptions.Left);
            var prog = Node("Progress", col); LE(prog, 12);
            Paint(prog, UiRole.Fold);
            var fill = Node("Fill", prog);
            fill.anchorMin = Vector2.zero; fill.anchorMax = new Vector2(0, 1); fill.offsetMin = fill.offsetMax = Vector2.zero;
            Paint(fill, UiRole.Positive);
            view.Progress = prog.gameObject; view.ProgressFill = fill;
            prog.gameObject.SetActive(false);
            var sp2 = Node("Spacer", col); LE(sp2, 0, 1);
            var go = Node("Go", col); LE(go, 55);
            view.Go = Btn(go, BtnKind.Primary, KraftText.Upcoming, 17.6f, false);
            return view;
        }

        static TMP_Text Row(Transform parent, string label)
        {
            var row = Node(label, parent);
            HStack(row, 12, 0, 0, 0, 0, TextAnchor.MiddleLeft);
            var l = Text(row, "Label", UiRole.Text, 16, FontStyles.Normal, label, TextAlignmentOptions.Left, true);
            LE((RectTransform)l.transform, -1, -1, -1, 1);
            return Heavy(Text(row, "Value", UiRole.Text, 16, FontStyles.Bold, "0:00.0", TextAlignmentOptions.Right));
        }
    }
}
