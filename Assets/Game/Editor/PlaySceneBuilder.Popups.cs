using KraftForm.Game;
using KraftForm.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace KraftForm.EditorTools
{
    // Popups of the UI prefab (.overlay .card.modal, .pausepop, .setpop, .cele). Sizes in CSS px.
    public static partial class PlaySceneBuilder
    {
        /// <summary>
        /// A full-screen overlay with a modal card. <paramref name="pause"/>: the opaque pause scrim that hides the
        /// board (kraft + 72% ink), centred text; otherwise the 50% dim, text on the left.
        /// </summary>
        static RectTransform Overlay(Transform parent, string name, bool pause, out RectTransform card, out Button backdrop)
        {
            var ov = Node(name, parent);
            Stretch(ov);
            var bgImg = Paint(ov, pause ? UiRole.Background : UiRole.Overlay, 1f, true, Scrim);
            Graphic scrimImg = null;
            backdrop = ov.gameObject.AddComponent<Button>();
            backdrop.transition = Selectable.Transition.None;
            var nav = backdrop.navigation; nav.mode = Navigation.Mode.None; backdrop.navigation = nav;
            if (pause)
            {
                var scrim = Node("Scrim", ov);
                Stretch(scrim);
                scrimImg = Paint(scrim, UiRole.Text, 0.88f, false, Scrim);   // 72% ink in the reference; raised for linear-space blending
            }
            var area = Node("Area", ov);
            Stretch(area, 24 * U, 24 * U, 24 * U, 24 * U);
            var clip = Clip(area);
            card = Node("Card", clip.transform);
            card.anchorMin = card.anchorMax = card.pivot = new Vector2(0.5f, 0.5f);
            card.sizeDelta = new Vector2(Mathf.Min(320, 360 - 48) * U, 100);
            var img = Paper(card, UiRole.Surface, "paper_card", ModalSlice, true);
            DropShadow(img, 4, 0.6f);
            Flap(card, UiRole.Fold, "paper_card", ModalSlice);
            VStack(card, pause ? 10 : 10, 20, 20, 20, 20, pause ? TextAnchor.UpperCenter : TextAnchor.UpperLeft);
            FitHeight(card);
            Motion(ov, card, clip, scrimImg != null ? new Graphic[] { bgImg, scrimImg } : new Graphic[] { bgImg });
            ov.gameObject.SetActive(false);
            return ov;
        }

        /// <summary>The clip shape of a popup card (diamond open / close), stretched over <paramref name="parent"/>, off until it moves.</summary>
        static DiamondClipGraphic Clip(Transform parent)
        {
            var rt = Node("Clip", parent);
            Stretch(rt);
            rt.gameObject.AddComponent<CanvasRenderer>();
            var g = rt.gameObject.AddComponent<DiamondClipGraphic>();
            g.raycastTarget = false;
            g.color = Color.white;   // never shown: the mask hides its graphic
            g.enabled = false;
            var m = rt.gameObject.AddComponent<Mask>();
            m.showMaskGraphic = false;
            m.enabled = false;
            return g;
        }

        static PopupMotion Motion(RectTransform popup, RectTransform card, DiamondClipGraphic clip, Graphic[] scrims)
        {
            var m = popup.gameObject.AddComponent<PopupMotion>();
            m.Card = card;
            m.Clip = clip;
            m.ClipMask = clip.GetComponent<Mask>();
            m.Scrims = scrims;
            return m;
        }

        static PopupView BuildPause(Transform parent)
        {
            var ov = Overlay(parent, "Pause", true, out var card, out _);
            var view = ov.gameObject.AddComponent<PopupView>();
            view.Card = card;
            view.Motion = ov.GetComponent<PopupMotion>();
            var crane = Crane(card, "Crane", 64, true);
            LE(crane, 64 * 0.64f, -1, 64);
            card.GetComponent<VerticalLayoutGroup>().childForceExpandWidth = false;
            view.Title = Disp(Text(card, "Title", UiRole.Text, 23.2f, FontStyles.Bold, KraftText.Paused, TextAlignmentOptions.Center, true));
            view.Note = Text(card, "Note", UiRole.TextMuted, 16, FontStyles.Normal, KraftText.PausedNote, TextAlignmentOptions.Center, true);
            view.A = CardBtn(card, "Resume", BtnKind.Primary, KraftText.Resume);
            view.B = CardBtn(card, "GiveUp", BtnKind.Normal, KraftText.GiveUpReplay);
            view.C = CardBtn(card, "Home", BtnKind.Normal, KraftText.Home);
            return view;
        }

        static LabeledButton CardBtn(Transform card, string name, BtnKind kind, string text)
        {
            var rt = Node(name, card);
            LE(rt, kind == BtnKind.Primary ? 55 : 48, -1, 272);
            return Btn(rt, kind, text, kind == BtnKind.Primary ? 17.6f : 16);
        }

        /// <summary>A question or notice card: title, note, a main button (danger or primary) and an optional second one.</summary>
        static PopupView BuildQuestion(Transform parent, string name, string title, string note, string yes, string no, bool pause, bool primary = false)
        {
            var ov = Overlay(parent, name, pause, out var card, out _);
            var view = ov.gameObject.AddComponent<PopupView>();
            view.Card = card;
            view.Motion = ov.GetComponent<PopupMotion>();
            var align = pause ? TextAlignmentOptions.Center : TextAlignmentOptions.Left;
            view.Title = Disp(Text(card, "Title", UiRole.Text, 23.2f, FontStyles.Bold, title, align, true));
            view.Note = Text(card, "Note", UiRole.TextMuted, 16, FontStyles.Normal, note, align, true);
            view.A = CardBtn(card, "Yes", primary ? BtnKind.Primary : BtnKind.Danger, yes);
            if (no != null) view.B = CardBtn(card, "No", BtnKind.Normal, no);
            if (name == "ResetConfirm") ov.SetAsLastSibling();
            return view;
        }

        static SettingsView BuildSettings(Transform parent)
        {
            var ov = Overlay(parent, "Settings", false, out var card, out var backdrop);
            var view = ov.gameObject.AddComponent<SettingsView>();
            view.Backdrop = backdrop;
            view.Motion = ov.GetComponent<PopupMotion>();
            card.GetComponent<VerticalLayoutGroup>().spacing = 6 * U;
            var bar = Node("Bar", card);
            LE(bar, 44);
            HStack(bar, 10, 0, 0, 0, 0, TextAnchor.MiddleLeft);
            var t = Disp(Text(bar, "Title", UiRole.Text, 23.2f, FontStyles.Bold, KraftText.Settings, TextAlignmentOptions.Left, true));
            LE((RectTransform)t.transform, -1, -1, -1, 1);
            view.Close = IconBtn(bar, "Close", "icon_close");
            SegRow(card, KraftText.Sound, KraftText.On, KraftText.Off, true, out view.SoundOn, out view.SoundOff);
            SegRow(card, KraftText.Music, KraftText.On, KraftText.Off, true, out view.MusicOn, out view.MusicOff);
            SegRow(card, KraftText.Vibrate, KraftText.On, KraftText.Off, true, out view.VibrateOn, out view.VibrateOff);
            SegRow(card, KraftText.Language, "VI", "EN", false, out view.LangVi, out view.LangEn);
            var reset = Node("Reset", card); LE(reset, 48);
            view.Reset = Btn(reset, BtnKind.Danger, KraftText.Reset).Button;
            // the "progress is saved on this device only" line of v9.1 is left out (owner, 2026-12-03)
            var priv = Node("Privacy", card); LE(priv, 44);
            view.Privacy = Btn(priv, BtnKind.Normal, KraftText.PrivacyOptions).Button;
            view.Version = Text(card, "Version", UiRole.TextMuted, 12, FontStyles.Normal, "KraftForm: Puzzle", TextAlignmentOptions.Center);
            view.Version.raycastTarget = true;
            view.VersionTap = view.Version.gameObject.AddComponent<Button>();
            view.VersionTap.transition = Selectable.Transition.None;
            return view;
        }

        /// <summary>A settings row: label left, a two-button segment right (.seg on the fold colour, pressed = accent).</summary>
        static void SegRow(Transform card, string label, string a, string b, bool loc, out LabeledButton on, out LabeledButton off)
        {
            var row = Node(label, card);
            LE(row, 44);
            HStack(row, 12, 0, 0, 0, 0, TextAnchor.MiddleLeft);
            string icon = label == KraftText.Sound ? "icon_sound_on" : label == KraftText.Music ? "icon_music"
                : label == KraftText.Vibrate ? "icon_vibration" : "icon_language";
            var ic = Node("Icon", row);
            LE(ic, 20, -1, 20);
            Paint(ic, UiRole.TextMuted, 1, false, icon).preserveAspect = true;
            var l = Text(row, "Label", UiRole.Text, 16, FontStyles.Normal, label, TextAlignmentOptions.Left, true);
            LE((RectTransform)l.transform, -1, -1, -1, 1);
            var seg = Node("Seg", row);
            Paint(seg, UiRole.Fold);
            HStack(seg, 0);
            on = SegBtn(seg, a, loc);
            off = SegBtn(seg, b, loc);
        }

        static LabeledButton SegBtn(Transform seg, string text, bool loc)
        {
            var rt = Node(text, seg);
            LE(rt, 38, -1, 52);
            var img = Paint(rt, UiRole.Transparent, 1, true, Scrim);
            var b = rt.gameObject.AddComponent<Button>();
            b.targetGraphic = img;
            var nav = b.navigation; nav.mode = Navigation.Mode.None; b.navigation = nav;
            var t = Node("Text", rt); Stretch(t);
            return new LabeledButton { Button = b, Label = Label(t, UiRole.Text, 16, FontStyles.Bold, text, TextAlignmentOptions.Center, loc) };
        }

        /// <summary>.cele: the clear popup over the board, tap anywhere to go on.</summary>
        static ResultView BuildResult(Transform parent)
        {
            var ov = Node("Result", parent);
            Stretch(ov);
            var scrim = Paint(ov, UiRole.Overlay, 1, true, Scrim);
            var view = ov.gameObject.AddComponent<ResultView>();
            view.Tap = ov.gameObject.AddComponent<Button>();
            view.Tap.transition = Selectable.Transition.None;
            var nav = view.Tap.navigation; nav.mode = Navigation.Mode.None; view.Tap.navigation = nav;
            var clip = Clip(ov);
            var card = Node("Card", clip.transform);
            card.anchorMin = card.anchorMax = card.pivot = new Vector2(0.5f, 0.5f);
            card.sizeDelta = new Vector2(280 * U, 100);
            Card(card, 10);
            VStack(card, 0, 26, 26, 20, 16, TextAnchor.UpperCenter);
            FitHeight(card);
            view.Card = card;
            var stars = Node("Stars", card);
            LE(stars, 36);
            HStack(stars, 14 + 10, 0, 0, 0, 0, TextAnchor.MiddleCenter);
            for (int i = 0; i < 3; i++)
            {
                var holder = Node("Star" + i, stars);
                LE(holder, 24, -1, 24);
                var star = Node("Star", holder);
                Place(star, new Vector2(0.5f, 0.5f), 0, 0, 34, 34);
                Paint(star, UiRole.TextMuted, 0.28f, false, "icon_star").preserveAspect = true;
                var on = Node("On", star); Stretch(on);
                var lit = on.gameObject.AddComponent<Image>();
                lit.sprite = Spr("star"); lit.preserveAspect = true; lit.raycastTarget = false;
                view.StarsOn[i] = lit;
                view.Stars[i] = star;
            }
            view.Word = Disp(Text(card, "Word", UiRole.Accent, 40, FontStyles.Bold, "Excellent!"));
            view.Word.enableAutoSizing = true; view.Word.fontSizeMin = 28 * U; view.Word.fontSizeMax = 40 * U;
            view.Word.textWrappingMode = TextWrappingModes.NoWrap;
            view.Sub = Text(card, "Sub", UiRole.TextMuted, 15.2f, FontStyles.Normal, "-");
            var tm = Heavy(Text(card, "Time", UiRole.Text, 32, FontStyles.Bold, "0:00.0", TextAlignmentOptions.Center, false, -0.02f));
            view.Time = tm;
            var badge = Node("Best", card);
            LE(badge, 24, -1, 130);
            Paper(badge, UiRole.Text, "paper_ribbon", 1.1f);
            var bt = Node("Text", badge); Stretch(bt);
            Label(bt, UiRole.Surface, 13.6f, FontStyles.Bold, KraftText.NewBest, TextAlignmentOptions.Center, true);
            view.BestBadge = badge.gameObject;
            view.Splits = Text(card, "Splits", UiRole.TextMuted, 12, FontStyles.Normal, "-");
            view.Motion = Motion(ov, card, clip, new Graphic[] { scrim });
            view.Burst = BuildBurst(ov);
            ov.gameObject.SetActive(false);
            return view;
        }

        /// <summary>The level-clear burst: 28 paper triangles (ui_tri_paper) in the six piece-colour roles, over the card.</summary>
        static WinBurst BuildBurst(Transform parent)
        {
            var rt = Node("Burst", parent);
            Stretch(rt);
            rt.pivot = new Vector2(0.5f, 0.5f);
            var burst = rt.gameObject.AddComponent<WinBurst>();
            burst.Bits = new Image[28];
            var roles = new[] { UiRole.Piece0, UiRole.Piece1, UiRole.Piece2, UiRole.Piece3, UiRole.Piece4, UiRole.Piece5 };
            for (int i = 0; i < burst.Bits.Length; i++)
            {
                var bit = Node("Tri" + i, rt);
                bit.anchorMin = bit.anchorMax = bit.pivot = new Vector2(0.5f, 0.5f);
                bit.sizeDelta = new Vector2(12 * U, 10.2f * U);   // the sprite's 100 x 85 shape, 12 CSS px wide
                var img = Paint(bit, roles[i % roles.Length], 1, false, "ui_tri_paper");
                img.preserveAspect = true;
                burst.Bits[i] = img;
                bit.gameObject.SetActive(false);
            }
            return burst;
        }
    }
}
