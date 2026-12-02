using UnityEngine;

namespace StudioTemplate.UI
{
    /// <summary>
    /// The UI canvas prefab root. Holds the screens; layout, sprites and animations are set in the prefab and the game
    /// only fills in text and listens to buttons. List every screen in <see cref="Screens"/>, then call
    /// <see cref="Show{T}"/> to switch.
    /// </summary>
    public sealed class UIRoot : MonoBehaviour
    {
        [Tooltip("Every screen under this canvas. Only the one shown is active.")]
        public UIScreen[] Screens = new UIScreen[0];
        [Tooltip("Dim layer shown under any open pop-up (optional).")]
        public GameObject Dim;

        /// <summary>Show the first screen of type T and hide the others. Returns it, or null when none is listed.</summary>
        public T Show<T>() where T : UIScreen
        {
            T found = null;
            foreach (var s in Screens)
            {
                if (s == null) continue;
                if (found == null && s is T match) found = match;
                else s.Hide();
            }
            if (found != null) found.Show();
            return found;
        }

        /// <summary>Show or hide the dim layer under a pop-up.</summary>
        public void SetDim(bool on)
        {
            if (Dim != null) Dim.SetActive(on);
        }
    }
}
