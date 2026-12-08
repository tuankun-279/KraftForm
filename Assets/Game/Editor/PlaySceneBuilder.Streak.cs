using KraftForm.Game;
using KraftForm.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace KraftForm.EditorTools
{
    // The streak chip on Home and the streak popup (owner pick N5 "paper fan" + the N1 cycle strip, 2026-12-08).
    // Art: the kit's paper triangle (kit_triangle) for every pleat and facet, kit_circle for the hub, icon_check for
    // the tick, kit_paper for the strip, paper_ribbon for the gold tags, the existing popup card, buttons and close icon.
    public static partial class PlaySceneBuilder
    {
        const float FanSpread = 180f / 7f;   // degrees per pleat

        /// <summary>
        /// One pleat of a fan whose hub is the anchor point of <paramref name="fan"/>: a paper triangle from the hub out
        /// to <paramref name="r"/> CSS px, centred on its day's angle (Monday on the left).
        /// </summary>
        static FanPleat Pleat(RectTransform fan, int i, float r, float tickSize, float edge)
        {
            float am = 180f - (i + 0.5f) * FanSpread;
            float w = 2 * r * Mathf.Tan(FanSpread * 0.5f * Mathf.Deg2Rad);
            var root = Node("Pleat" + i, fan);
            root.anchorMin = root.anchorMax = fan.pivot;
            root.pivot = new Vector2(0.5f, 1);   // the triangle's tip sits on the hub
            root.anchoredPosition = Vector2.zero;
            root.sizeDelta = new Vector2(w * U, r * U);
            root.localRotation = Quaternion.Euler(0, 0, am + 90);
            var p = new FanPleat { Root = root };

            var b = Node("Base", root); Stretch(b);
            p.Base = Paint(b, UiRole.Background, 1, false, "kit_triangle").GetComponent<ThemeRole>();
            var inner = Node("Inner", root);
            inner.anchorMin = inner.anchorMax = inner.pivot = new Vector2(0.5f, 1);
            inner.anchoredPosition = new Vector2(0, -edge * 2.2f * U);
            inner.sizeDelta = new Vector2((w - edge * 2.6f) * U, (r - edge * 3.2f) * U);
            Paint(inner, UiRole.Surface, 1, false, "kit_triangle");
            p.Inner = inner.gameObject;
            inner.gameObject.SetActive(false);
            // the darker facet: the right half of the same sheet in ink at low alpha
            var d = Node("Dark", root); Stretch(d);
            var dimg = Paint(d, UiRole.Text, 0.2f, false, "kit_triangle");
            dimg.type = Image.Type.Filled;
            dimg.fillMethod = Image.FillMethod.Horizontal;
            dimg.fillOrigin = (int)Image.OriginHorizontal.Right;
            dimg.fillAmount = 0.5f;
            p.Dark = dimg.GetComponent<ThemeRole>();
            if (tickSize > 0)
            {
                var t = Node("Tick", root);
                t.anchorMin = t.anchorMax = new Vector2(0.5f, 1);
                t.pivot = new Vector2(0.5f, 0.5f);
                t.anchoredPosition = new Vector2(0, -r * 0.72f * U);
                t.sizeDelta = new Vector2(tickSize * U, tickSize * U);
                t.localRotation = Quaternion.Euler(0, 0, -(am + 90));   // upright
                Paint(t, UiRole.OnAccent, 1, false, "icon_check");
                p.Tick = t.gameObject;
                t.gameObject.SetActive(false);
                var c = Node("Cover", root); Stretch(c);
                p.Cover = Paint(c, UiRole.Surface, 1, false, "kit_triangle");
                c.gameObject.SetActive(false);
            }
            return p;
        }

        static void Hub(RectTransform fan, float outer, float inner)
        {
            var h = Node("Hub", fan);
            h.anchorMin = h.anchorMax = fan.pivot; h.pivot = new Vector2(0.5f, 0.5f);
            h.anchoredPosition = Vector2.zero;
            h.sizeDelta = new Vector2(outer * U, outer * U);
            Paint(h, UiRole.Border, 1, false, "kit_circle");
            var c = Node("Pin", h);
            Place(c, new Vector2(0.5f, 0.5f), 0, 0, inner, inner);
            Paint(c, UiRole.Text, 1, false, "kit_circle");
        }

        /// <summary>A fan box of <paramref name="w"/> x <paramref name="h"/> CSS px with its hub at (hubX, hubY) from the top left.</summary>
        static RectTransform FanBox(Transform parent, string name, float w, float h, float hubX, float hubY)
        {
            var fan = Node(name, parent);
            fan.sizeDelta = new Vector2(w * U, h * U);
            fan.pivot = new Vector2(hubX / w, 1 - hubY / h);
            return fan;
        }

        /// <summary>Home's streak chip: a paper tile with the week's mini fan and the streak number.</summary>
        static StreakChip BuildStreakChip(Transform bar)
        {
            var rt = Node("StreakChip", bar);
            LE(rt, 44, -1, 96);
            var lb = Btn(rt, BtnKind.Icon, null);
            var chip = rt.gameObject.AddComponent<StreakChip>();
            chip.Button = lb.Button;
            var fan = FanBox(rt, "Fan", 40, 24, 20, 21);
            fan.anchorMin = fan.anchorMax = new Vector2(0, 0.5f);
            fan.anchoredPosition = new Vector2((8 + 20) * U, -(21 - 12) * U);
            for (int i = 0; i < 7; i++) chip.Pleats[i] = Pleat(fan, i, 18, 0, 1.2f);
            Hub(fan, 5, 2);
            var v = Node("Value", rt);
            Place(v, new Vector2(1, 0.5f), -12, 1, 40, 40);
            chip.Value = Disp(Label(v, UiRole.Text, 26, FontStyles.Bold, "0", TextAlignmentOptions.Right, false, 0, false));
            rt.gameObject.SetActive(false);
            return chip;
        }

        static StreakPopup BuildStreakPopup(Transform parent)
        {
            var ov = Overlay(parent, "Streak", false, out var card, out var backdrop);
            var view = ov.gameObject.AddComponent<StreakPopup>();
            view.Backdrop = backdrop;
            view.Motion = ov.GetComponent<PopupMotion>();
            var vg = card.GetComponent<VerticalLayoutGroup>();
            vg.childAlignment = TextAnchor.UpperCenter;
            vg.spacing = 6 * U;
            vg.padding = new RectOffset((int)(20 * U), (int)(20 * U), (int)(12 * U), (int)(20 * U));

            view.Close = IconBtn(card, "Close", "icon_close");
            view.Close.GetComponent<LayoutElement>().ignoreLayout = true;
            Place((RectTransform)view.Close.transform, new Vector2(1, 1), -8, -8, 44, 44);

            // the fan: 7 pleats of 108 px around a hub 124 px down, day names at the tips
            var box = Node("FanBox", card);
            LE(box, 134);
            var fan = FanBox(box, "Fan", 260, 134, 130, 124);
            fan.anchorMin = fan.anchorMax = new Vector2(0.5f, 0);
            fan.anchoredPosition = new Vector2(0, 10 * U);
            view.Fan = fan;
            for (int i = 0; i < 7; i++)
            {
                view.Pleats[i] = Pleat(fan, i, 108, 13, 2.2f);
                float am = (180f - (i + 0.5f) * FanSpread) * Mathf.Deg2Rad;
                var l = Node("Day" + i, fan);
                l.anchorMin = l.anchorMax = fan.pivot; l.pivot = new Vector2(0.5f, 0.5f);
                l.anchoredPosition = new Vector2(Mathf.Cos(am), Mathf.Sin(am)) * (121 * U);
                l.sizeDelta = new Vector2(32 * U, 16 * U);
                view.Pleats[i].Label = Label(l, UiRole.TextMuted, 13, FontStyles.Normal, KraftText.WeekDays[i], TextAlignmentOptions.Center, true, 0, false);
            }
            Hub(fan, 18, 6);

            // the streak number and "day streak"
            var count = Node("Count", card);
            HStack(count, 8, 0, 0, 0, 0, TextAnchor.MiddleCenter);
            view.Value = Disp(Text(count, "Value", UiRole.Text, 46, FontStyles.Bold, "0"));
            Text(count, "Days", UiRole.Text, 15, FontStyles.Bold, KraftText.StreakDays, TextAlignmentOptions.Center, true);
            view.Status = Text(card, "Status", UiRole.TextMuted, 13, FontStyles.Normal, "-");

            // the cycle: "n/30 days", 30 pleats, the gold "+3" tag
            var cyc = Node("Cycle", card);
            LE(cyc, 24);
            HStack(cyc, 8, 0, 0, 0, 0, TextAnchor.MiddleLeft);
            view.CycleText = Text(cyc, "Days", UiRole.Text, 13, FontStyles.Bold, "0/30", TextAlignmentOptions.Left);
            view.CycleText.textWrappingMode = TextWrappingModes.NoWrap;
            LE((RectTransform)view.CycleText.transform, -1, -1, 74);
            var strip = Node("Strip", cyc);
            LE(strip, 16, -1, -1, 1);
            HStack(strip, 0, 0, 0, 0, 0, TextAnchor.MiddleCenter, true);
            for (int i = 0; i < view.Strip.Length; i++)
            {
                var q = Node("Pleat" + i, strip);
                LE(q, i % 2 == 0 ? 16 : 13, -1, -1, 1);
                view.Strip[i] = Paint(q, UiRole.Fold, 1, false, Flat).GetComponent<ThemeRole>();
                if (i % 2 == 1) { var sh = Node("Shade", q); Stretch(sh); Paint(sh, UiRole.Text, 0.18f, false, Flat); }
            }
            var tag = Node("Tag", cyc);
            LE(tag, 22, -1, 34);
            Paper(tag, UiRole.Gold, "paper_ribbon", 1.1f);
            var tt = Node("Text", tag); Stretch(tt);
            view.CycleTag = Disp(Label(tt, UiRole.Text, 14, FontStyles.Bold, "+3", TextAlignmentOptions.Center, false, 0, false));

            // next reward and hints held
            var next = Node("Next", card);
            HStack(next, 8, 0, 0, 0, 0, TextAnchor.MiddleLeft);
            view.NextText = Text(next, "Next", UiRole.Text, 13, FontStyles.Normal, "-", TextAlignmentOptions.Left);
            LE((RectTransform)view.NextText.transform, -1, -1, -1, 1);
            view.HintsText = Text(next, "Hints", UiRole.TextMuted, 13, FontStyles.Normal, "-", TextAlignmentOptions.Right);

            // the reward of the clear being celebrated, and the full-box note
            var badge = Node("Badge", card);
            LE(badge, 30, -1, 200);
            Paper(badge, UiRole.Gold, "paper_ribbon", 1.1f);
            badge.gameObject.AddComponent<CanvasGroup>();
            var bt = Node("Text", badge); Stretch(bt);
            view.Badge = Label(bt, UiRole.Text, 14, FontStyles.Bold, "-", TextAlignmentOptions.Center, false, 0, false);
            view.BadgeBox = badge.gameObject;
            badge.gameObject.SetActive(false);
            view.FullNote = Text(card, "Full", UiRole.TextMuted, 13, FontStyles.Normal, "-");
            view.FullNote.gameObject.SetActive(false);

            view.PlayButton = CardBtn(card, "Play", BtnKind.Primary, KraftText.PlayDaily);
            view.CloseButton = CardBtn(card, "Done", BtnKind.Normal, KraftText.Close);
            return view;
        }
    }
}
