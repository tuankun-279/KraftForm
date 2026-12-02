using System.Collections.Generic;
using UnityEngine;

namespace KraftForm.Game
{
    /// <summary>
    /// One look of the game (for example dark or light): UI colours by role plus a camera background and an optional
    /// backdrop picture. Create assets with Assets > Create > KraftForm > Theme and pass one to
    /// <see cref="Themes.Set"/>. A game may add its own fields (for example world or board colours) here.
    /// </summary>
    [CreateAssetMenu(menuName = "KraftForm/Theme", fileName = "Theme")]
    public sealed class GameTheme : ScriptableObject
    {
        public bool Dark = true;

        [Header("UI")]
        public List<RoleColor> Ui = new List<RoleColor>();

        [Header("World")]
        public Color CameraBackground = Color.black;
        [Tooltip("Full-screen picture behind the game. Empty = plain Background colour.")]
        public Sprite Backdrop;

        [Header("Board")]
        public BoardPalette Board = new BoardPalette();

        /// <summary>The colour of a role; white when the theme does not list the role.</summary>
        public Color Get(UiRole role)
        {
            if (role == UiRole.Transparent) return new Color(1, 1, 1, 0);
            foreach (var r in Ui) if (r.Role == role) return r.Color;
            return Color.white;
        }
    }
}
