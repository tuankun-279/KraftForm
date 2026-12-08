using System;
using UnityEngine;

namespace KraftForm.Game
{
    /// <summary>
    /// What a UI element is, so the theme can colour it. Set on the element's ThemeRole component.
    /// Keep new roles at the end: assets store the role by number.
    /// </summary>
    public enum UiRole
    {
        None,
        Background,   // screen background
        Surface,      // cards, panels, list rows
        Text,         // primary text
        TextMuted,    // secondary text and hints
        Accent,       // primary buttons, highlights, selected state
        Positive,     // success, win, confirm
        Negative,     // error, danger, lose
        OnAccent,     // text or icon drawn on top of Accent
        Overlay,      // dim layer behind dialogs
        Border,       // lines, outlines, empty tracks
        Transparent,  // always fully transparent
        Fold,         // folded paper corner (--fold)
        AccentLight,  // folded corner of an accent button (accent 60% toward white)
        Shadow,       // paper drop shadow (--shadow)
        Gold,         // stars and the first silhouette (--t0)
        GoldLight,    // lighter half of a star
        PositiveText, // success text on paper (--good-ink)
        Tagline,      // home tagline (--tagline)
        Piece0,       // piece colours --p0..--p5 (level-clear paper triangles)
        Piece1,
        Piece2,
        Piece3,
        Piece4,
        Piece5
    }

    [Serializable]
    public struct RoleColor
    {
        public UiRole Role;
        public Color Color;
        public RoleColor(UiRole role, Color color) { Role = role; Color = color; }
    }

    /// <summary>The theme in use. UI elements with a ThemeRole recolour themselves when it changes.</summary>
    public static class Themes
    {
        public static GameTheme Current { get; private set; }
        public static bool IsDark => Current == null || Current.Dark;
        public static event Action Changed;

        public static void Set(GameTheme theme)
        {
            if (theme == null) return;
            Current = theme;
            Changed?.Invoke();
        }
    }
}
