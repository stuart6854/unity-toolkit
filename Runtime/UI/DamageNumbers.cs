#if TOOLKIT_UITOOLKIT
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace StuMillman.Toolkit.UI
{
    /// <summary>
    /// Floating numbers/text over world positions that rise and fade. Pooled; no setup needed.
    /// <code>
    /// DamageNumbers.Show(hit.point, damage, critical: damage > 50);
    /// DamageNumbers.Show(transform.position + Vector3.up * 2f, "+25", Color.green);
    /// </code>
    /// </summary>
    public static class DamageNumbers
    {
        public static Color NormalColor = Color.white;
        public static Color CriticalColor = new(1f, 0.8f, 0.2f);
        public static float Lifetime = 0.9f;
        public static float RiseHeight = 1.2f;
        public static int FontSize = 30;

        /// <summary>Camera used to place numbers. Defaults to Camera.main.</summary>
        public static Camera Camera;

        struct Active
        {
            public Label Label;
            public Vector3 World;
            public Vector3 Drift;
            public float Age;
            public float Scale;
        }

        static readonly List<Active> Items = new();
        static readonly Stack<Label> Free = new();
        static VisualElement _layer;
        static bool _hooked;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            Items.Clear();
            Free.Clear();
            _layer = null;
            _hooked = false;
            Camera = null;
        }

        /// <summary>Shows a rounded number. Criticals are bigger and use <see cref="CriticalColor"/>.</summary>
        public static void Show(Vector3 worldPosition, float amount, bool critical = false) =>
            Show(worldPosition, Mathf.RoundToInt(amount).ToString(), critical ? CriticalColor : NormalColor, critical ? 1.5f : 1f);

        /// <summary>Shows any text (e.g. "+25", "Blocked", "Miss").</summary>
        public static void Show(Vector3 worldPosition, string text, Color color, float scale = 1f)
        {
            if (_layer == null || _layer.panel == null) _layer = RuntimeOverlay.Layer("toolkit-damage-numbers", 10);
            if (!_hooked)
            {
                RuntimeOverlay.Updated += Tick;
                _hooked = true;
            }

            var label = Free.Count > 0 ? Free.Pop() : Create();
            label.text = text;
            label.style.color = color;
            label.style.fontSize = FontSize * scale;
            label.style.opacity = 1f;
            label.style.display = DisplayStyle.None; // shown once placed
            if (label.parent != _layer) _layer.Add(label);

            Items.Add(new Active
            {
                Label = label,
                World = worldPosition,
                Drift = new Vector3(Random.Range(-0.4f, 0.4f), 0f, Random.Range(-0.4f, 0.4f)),
                Scale = scale,
            });
        }

        static Label Create()
        {
            var label = new Label { pickingMode = PickingMode.Ignore };
            var s = label.style;
            s.position = Position.Absolute;
            s.unityFontStyleAndWeight = FontStyle.Bold;
            s.unityTextAlign = TextAnchor.MiddleCenter;
            s.translate = new Translate(Length.Percent(-50), Length.Percent(-50));
            s.unityTextOutlineWidth = 1.5f;
            s.unityTextOutlineColor = new Color(0f, 0f, 0f, 0.9f);
            s.textShadow = new TextShadow { offset = new Vector2(2f, 2f), blurRadius = 2f, color = new Color(0f, 0f, 0f, 0.6f) };
            return label;
        }

        static void Tick()
        {
            var cam = Camera != null ? Camera : Camera.main;
            var dt = Time.unscaledDeltaTime;

            for (var i = Items.Count - 1; i >= 0; i--)
            {
                var item = Items[i];
                item.Age += dt;
                var t = item.Age / Lifetime;

                if (t >= 1f || item.Label.panel == null)
                {
                    item.Label.style.display = DisplayStyle.None;
                    Free.Push(item.Label);
                    Items.RemoveAt(i);
                    continue;
                }

                var ease = 1f - (1f - t) * (1f - t); // ease out
                var world = item.World + Vector3.up * (RiseHeight * ease) + item.Drift * ease;
                if (RuntimeOverlay.WorldToOverlay(world, cam, out var pos))
                {
                    var s = item.Label.style;
                    s.display = DisplayStyle.Flex;
                    s.left = pos.x;
                    s.top = pos.y;
                    s.opacity = t < 0.6f ? 1f : 1f - (t - 0.6f) / 0.4f;
                    var pop = t < 0.12f ? Mathf.Lerp(1.5f, 1f, t / 0.12f) : 1f;
                    s.scale = new Scale(new Vector3(pop, pop, 1f));
                }
                else
                {
                    item.Label.style.display = DisplayStyle.None;
                }

                Items[i] = item;
            }
        }
    }
}
#endif
