using System;
using UnityEngine;

namespace KraftForm.Game
{
    /// <summary>
    /// Colours of the play board, from the reference's CSS tokens (--board, --hole, --t0.., --o0.., --p0..). Part of a
    /// <see cref="GameTheme"/> so the board never hard-codes a colour.
    /// </summary>
    [Serializable]
    public sealed class BoardPalette
    {
        [Tooltip("--board: the kraft table under the cells")] public Color Table = Color.gray;
        [Tooltip("--hole: an empty silhouette cell")] public Color Hole = Color.white;
        [Tooltip("--dot: the diamond on a free (wall) cell")] public Color Dot = Color.black;
        [Tooltip("--paper: the tray panel")] public Color Paper = Color.white;
        [Tooltip("--fold: the folded corner of paper")] public Color Fold = Color.gray;
        [Tooltip("--shadow")] public Color Shadow = new Color(0, 0, 0, 0.28f);
        [Tooltip("--t0..--t2: a finished silhouette")] public Color[] Targets = new Color[3];
        [Tooltip("--o0..--o2: silhouette outline and glyph")] public Color[] Outlines = new Color[3];
        [Tooltip("--p0..--p6: piece colours, by tray index")] public Color[] Pieces = new Color[7];
        [Tooltip("Crease line on a folded cell (rgba(255,255,255,.55))")] public Color Crease = new Color(1, 1, 1, 0.55f);
        [Tooltip("Flash over a silhouette that has just been finished")] public Color Flash = Color.white;
        [Tooltip("--ink: outline of the guide hand")] public Color Ink = Color.black;
        [Tooltip("--fiber-a: kraft background line every 7 px at 100deg")] public Color FiberA = new Color(90 / 255f, 60 / 255f, 25 / 255f, 0.08f);
        [Tooltip("--fiber-b: kraft background line every 11 px at 10deg")] public Color FiberB = new Color(1f, 240 / 255f, 215 / 255f, 0.12f);
        [Range(0, 1), Tooltip("How far the light half of a folded cell is blended toward white")] public float FoldLight = 0.3f;

        public Color Piece(int index) => Pieces.Length == 0 ? Color.white : Pieces[index % Pieces.Length];

        /// <summary>mix() of the reference: blend toward white by <see cref="FoldLight"/>.</summary>
        public Color Light(Color c) => new Color(c.r + (1 - c.r) * FoldLight, c.g + (1 - c.g) * FoldLight, c.b + (1 - c.b) * FoldLight, c.a);
    }
}
