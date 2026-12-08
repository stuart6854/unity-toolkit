#if TOOLKIT_UITOOLKIT
using UnityEngine;
using UnityEngine.UIElements;

namespace StuMillman.Toolkit.UI
{
    public enum ToastType { Info, Success, Warning, Error }

    /// <summary>
    /// Short notifications stacked in a screen corner. No setup needed.
    /// <code>Toasts.Show("Picked up Key Card", ToastType.Success);</code>
    /// </summary>
    public static class Toasts
    {
        /// <summary>Default seconds a toast stays visible.</summary>
        public static float Duration = 3f;

        /// <summary>Oldest toasts are removed beyond this count.</summary>
        public static int MaxVisible = 5;

        /// <summary>Screen corner for toasts.</summary>
        public static Corner Position = Corner.TopRight;

        public enum Corner { TopLeft, TopRight, BottomLeft, BottomRight }

        static VisualElement _container;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => _container = null;

        public static Color ColorOf(ToastType type) => type switch
        {
            ToastType.Success => new Color(0.3f, 0.8f, 0.4f),
            ToastType.Warning => new Color(1f, 0.75f, 0.2f),
            ToastType.Error => new Color(0.95f, 0.3f, 0.3f),
            _ => new Color(0.4f, 0.65f, 1f),
        };

        /// <summary>Shows a toast. <paramref name="duration"/> below 0 uses <see cref="Duration"/>.</summary>
        public static VisualElement Show(string message, ToastType type = ToastType.Info, float duration = -1f)
        {
            var container = Container();
            var toast = new Label(message) { pickingMode = PickingMode.Ignore };
            var s = toast.style;
            s.backgroundColor = new Color(0.08f, 0.08f, 0.1f, 0.88f);
            s.color = Color.white;
            s.fontSize = 20;
            s.paddingLeft = 14; s.paddingRight = 16; s.paddingTop = 8; s.paddingBottom = 8;
            s.marginTop = 4; s.marginBottom = 4;
            s.borderLeftWidth = 5;
            s.borderLeftColor = ColorOf(type);
            s.borderTopLeftRadius = s.borderTopRightRadius = s.borderBottomLeftRadius = s.borderBottomRightRadius = 6;
            s.maxWidth = 520;
            s.whiteSpace = WhiteSpace.Normal;
            s.opacity = 0f;

            var bottom = Position is Corner.BottomLeft or Corner.BottomRight;
            if (bottom) container.Add(toast); else container.Insert(0, toast);
            while (container.childCount > Mathf.Max(1, MaxVisible))
                container.RemoveAt(bottom ? 0 : container.childCount - 1);

            toast.experimental.animation.Start(0f, 1f, 150, (e, v) => e.style.opacity = v);
            var ms = (long)(1000 * (duration < 0f ? Duration : duration));
            toast.schedule.Execute(() =>
                toast.experimental.animation.Start(1f, 0f, 300, (e, v) => e.style.opacity = v)
                    .OnCompleted(toast.RemoveFromHierarchy)).ExecuteLater(ms);
            return toast;
        }

        /// <summary>Removes all toasts.</summary>
        public static void Clear() => _container?.Clear();

        static VisualElement Container()
        {
            if (_container != null && _container.panel != null) return _container;

            _container = new VisualElement { name = "toasts", pickingMode = PickingMode.Ignore };
            var s = _container.style;
            s.position = UnityEngine.UIElements.Position.Absolute;
            var left = Position is Corner.TopLeft or Corner.BottomLeft;
            var top = Position is Corner.TopLeft or Corner.TopRight;
            if (left) s.left = 24; else s.right = 24;
            if (top) s.top = 24; else s.bottom = 24;
            s.alignItems = left ? Align.FlexStart : Align.FlexEnd;
            RuntimeOverlay.Layer("toolkit-toasts", 30).Add(_container);
            return _container;
        }
    }
}
#endif
