#if TOOLKIT_UITOOLKIT
using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace StuMillman.Toolkit.UI
{
    /// <summary>
    /// A screen-space UI Toolkit panel created on demand (no scene setup or assets needed). Used by toasts,
    /// damage numbers, the stats overlay and interaction prompts. Each feature draws in its own named layer.
    /// </summary>
    public static class RuntimeOverlay
    {
        static UIDocument _document;
        static PanelSettings _settings;

        /// <summary>Called every frame (unscaled) while the overlay exists.</summary>
        public static event Action Updated;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            _document = null;
            _settings = null;
            Updated = null;
        }

        /// <summary>The overlay's root element. Clicks pass through it.</summary>
        public static VisualElement Root
        {
            get
            {
                Ensure();
                return _document.rootVisualElement;
            }
        }

        /// <summary>The panel, e.g. for converting world positions with RuntimePanelUtils.</summary>
        public static IPanel Panel => Root.panel;

        /// <summary>Gets or creates a full-screen layer. Higher <paramref name="order"/> draws on top.</summary>
        public static VisualElement Layer(string name, int order = 0)
        {
            var root = Root;
            var layer = root.Q(name);
            if (layer != null) return layer;

            layer = new VisualElement { name = name, pickingMode = PickingMode.Ignore };
            layer.style.position = Position.Absolute;
            layer.style.left = layer.style.right = layer.style.top = layer.style.bottom = 0;
            layer.userData = order;

            var index = 0;
            while (index < root.childCount && root[index].userData is int o && o <= order) index++;
            root.Insert(index, layer);
            return layer;
        }

        static void Ensure()
        {
            if (_document != null) return;

            var go = new GameObject("[Toolkit Overlay]");
            UnityEngine.Object.DontDestroyOnLoad(go);

            _settings = ScriptableObject.CreateInstance<PanelSettings>();
            _settings.name = "Toolkit Overlay";
            _settings.themeStyleSheet = ScriptableObject.CreateInstance<ThemeStyleSheet>();
            _settings.scaleMode = PanelScaleMode.ScaleWithScreenSize;
            _settings.referenceResolution = new Vector2Int(1920, 1080);
            _settings.screenMatchMode = PanelScreenMatchMode.MatchWidthOrHeight;
            _settings.match = 0.5f;
            _settings.sortingOrder = 1000;

            _document = go.AddComponent<UIDocument>();
            _document.panelSettings = _settings;
            _document.rootVisualElement.pickingMode = PickingMode.Ignore;
            go.AddComponent<Runner>();
        }

        /// <summary>Converts a world position to overlay coordinates. Returns false if it's behind the camera.</summary>
        public static bool WorldToOverlay(Vector3 world, Camera camera, out Vector2 position)
        {
            position = default;
            if (camera == null) return false;
            var viewport = camera.WorldToViewportPoint(world);
            if (viewport.z <= 0f) return false;
            position = RuntimePanelUtils.CameraTransformWorldToPanel(Panel, world, camera);
            return true;
        }

        sealed class Runner : MonoBehaviour
        {
            void Update() => Updated?.Invoke();
        }
    }
}
#endif
