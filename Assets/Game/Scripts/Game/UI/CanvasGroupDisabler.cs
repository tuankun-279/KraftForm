using UnityEngine;
using UnityEngine.UI;

namespace KraftForm.Game
{
    /// <summary>.btn:disabled { opacity: .5 }: fades the whole button (label included) while it is not interactable.</summary>
    [RequireComponent(typeof(Selectable))]
    public sealed class CanvasGroupDisabler : MonoBehaviour
    {
        Selectable _sel;
        CanvasGroup _group;
        bool _last = true;

        void Awake()
        {
            _sel = GetComponent<Selectable>();
            if (!TryGetComponent(out _group)) _group = gameObject.AddComponent<CanvasGroup>();
        }

        void LateUpdate()
        {
            bool on = _sel.IsInteractable();
            if (on == _last) return;
            _last = on;
            _group.alpha = on ? 1f : 0.5f;
        }
    }
}
