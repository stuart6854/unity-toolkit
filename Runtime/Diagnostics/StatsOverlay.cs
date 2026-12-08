#if TOOLKIT_UITOOLKIT
using System.Text;
using StuMillman.Toolkit.UI;
using Unity.Profiling;
using UnityEngine;
using UnityEngine.Profiling;
using UnityEngine.UIElements;
#if TOOLKIT_INPUTSYSTEM && ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace StuMillman.Toolkit.Diagnostics
{
    /// <summary>
    /// FPS, frame-time graph, memory, GC and rendering stats in a screen corner. Toggle with F3 (configurable).
    /// Add the component to a bootstrap object, or call <see cref="Enable"/> from code.
    /// Draw calls, batches and GC-per-frame need the Editor or a Development Build.
    /// </summary>
    [AddComponentMenu("Toolkit/Diagnostics/Stats Overlay")]
    public class StatsOverlay : MonoBehaviour
    {
        [Tooltip("Visible when the game starts.")]
        public bool visibleOnStart = true;

#if TOOLKIT_INPUTSYSTEM && ENABLE_INPUT_SYSTEM
        [Tooltip("Toggle key.")]
        public Key toggleKey = Key.F3;
#else
        [Tooltip("Toggle key.")]
        public KeyCode toggleKey = KeyCode.F3;
#endif

        [Tooltip("Show memory, GC and rendering counters as well as FPS.")]
        public bool detailed = true;

        [Tooltip("Top of the graph, in milliseconds.")]
        [Min(5f)] public float graphMaxMs = 50f;

        [Tooltip("Only run in the Editor and Development Builds.")]
        public bool developmentOnly = true;

        const int Samples = 240;

        public static StatsOverlay Instance { get; private set; }

        /// <summary>Creates the overlay if there isn't one (kept across scene loads).</summary>
        public static StatsOverlay Enable()
        {
            if (Instance != null) return Instance;
            var go = new GameObject("[Stats Overlay]");
            DontDestroyOnLoad(go);
            return go.AddComponent<StatsOverlay>();
        }

        public bool Visible
        {
            get => _visible;
            set
            {
                _visible = value;
                if (_panel != null) _panel.style.display = value ? DisplayStyle.Flex : DisplayStyle.None;
            }
        }

        bool _visible;

        readonly float[] _frameMs = new float[Samples];
        int _head;
        int _count;
        float _refreshTimer;
        VisualElement _panel;
        Label _text;
        VisualElement _graph;
        readonly StringBuilder _sb = new();

        ProfilerRecorder _gcAlloc, _drawCalls, _batches, _setPass, _triangles;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => Instance = null;

        void OnEnable()
        {
            if (developmentOnly && !Debug.isDebugBuild)
            {
                enabled = false;
                return;
            }

            Instance = this;
            BuildUI();
            Visible = visibleOnStart;

            _gcAlloc = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "GC Allocated In Frame");
            _drawCalls = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Draw Calls Count");
            _batches = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Batches Count");
            _setPass = ProfilerRecorder.StartNew(ProfilerCategory.Render, "SetPass Calls Count");
            _triangles = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Triangles Count");
        }

        void OnDisable()
        {
            if (Instance == this) Instance = null;
            _panel?.RemoveFromHierarchy();
            _panel = null;
            _gcAlloc.Dispose();
            _drawCalls.Dispose();
            _batches.Dispose();
            _setPass.Dispose();
            _triangles.Dispose();
        }

        void BuildUI()
        {
            _panel = new VisualElement { name = "stats-overlay", pickingMode = PickingMode.Ignore };
            var s = _panel.style;
            s.position = Position.Absolute;
            s.left = 12;
            s.top = 12;
            s.width = 260;
            s.backgroundColor = new Color(0f, 0f, 0f, 0.6f);
            s.paddingLeft = s.paddingRight = 8;
            s.paddingTop = s.paddingBottom = 6;
            s.borderTopLeftRadius = s.borderTopRightRadius = s.borderBottomLeftRadius = s.borderBottomRightRadius = 4;

            _text = new Label { pickingMode = PickingMode.Ignore };
            _text.style.color = Color.white;
            _text.style.fontSize = 14;
            _text.style.whiteSpace = WhiteSpace.Normal;
            _panel.Add(_text);

            _graph = new VisualElement { pickingMode = PickingMode.Ignore };
            _graph.style.height = 60;
            _graph.style.marginTop = 4;
            _graph.style.backgroundColor = new Color(1f, 1f, 1f, 0.05f);
            _graph.generateVisualContent += DrawGraph;
            _panel.Add(_graph);

            RuntimeOverlay.Layer("toolkit-stats", 100).Add(_panel);
        }

        void Update()
        {
            if (TogglePressed()) Visible = !Visible;

            _frameMs[_head] = Time.unscaledDeltaTime * 1000f;
            _head = (_head + 1) % Samples;
            _count = Mathf.Min(_count + 1, Samples);

            if (!Visible) return;
            _graph.MarkDirtyRepaint();

            _refreshTimer -= Time.unscaledDeltaTime;
            if (_refreshTimer > 0f) return;
            _refreshTimer = 0.25f;
            UpdateText();
        }

        bool TogglePressed()
        {
#if TOOLKIT_INPUTSYSTEM && ENABLE_INPUT_SYSTEM
            var keyboard = Keyboard.current;
            return keyboard != null && keyboard[toggleKey].wasPressedThisFrame;
#elif ENABLE_LEGACY_INPUT_MANAGER
            return UnityEngine.Input.GetKeyDown(toggleKey);
#else
            return false;
#endif
        }

        void UpdateText()
        {
            float sum = 0f, min = float.MaxValue, max = 0f;
            var recent = Mathf.Min(_count, 60);
            for (var i = 0; i < recent; i++)
            {
                var ms = _frameMs[(_head - 1 - i + Samples) % Samples];
                sum += ms;
                if (ms < min) min = ms;
                if (ms > max) max = ms;
            }

            var avg = recent > 0 ? sum / recent : 0f;
            _sb.Clear();
            _sb.Append("<b>").Append(avg > 0f ? (1000f / avg).ToString("0") : "-").Append(" FPS</b>  ")
                .Append(avg.ToString("0.0")).Append(" ms  (").Append(min.ToString("0.0")).Append('-')
                .Append(max.ToString("0.0")).Append(')');

            if (detailed)
            {
                _sb.Append("\nMemory ").Append(Mb(Profiler.GetTotalAllocatedMemoryLong())).Append(" / ")
                    .Append(Mb(Profiler.GetTotalReservedMemoryLong())).Append(" MB");
                _sb.Append("\nGC heap ").Append(Mb(System.GC.GetTotalMemory(false))).Append(" MB");
                if (_gcAlloc.Valid) _sb.Append(", ").Append((_gcAlloc.LastValue / 1024f).ToString("0.0")).Append(" KB/frame");
                if (_drawCalls.Valid)
                {
                    _sb.Append("\nDraw calls ").Append(_drawCalls.LastValue)
                        .Append("  Batches ").Append(_batches.Valid ? _batches.LastValue : 0)
                        .Append("\nSetPass ").Append(_setPass.Valid ? _setPass.LastValue : 0)
                        .Append("  Tris ").Append(_triangles.Valid ? (_triangles.LastValue / 1000f).ToString("0.0") + "k" : "-");
                }
                else
                {
                    _sb.Append("\n<i>Render counters need a Development Build</i>");
                }
            }

            _text.text = _sb.ToString();
        }

        static string Mb(long bytes) => (bytes / (1024f * 1024f)).ToString("0");

        void DrawGraph(MeshGenerationContext ctx)
        {
            var rect = _graph.contentRect;
            if (rect.width <= 0f || _count < 2) return;
            var p = ctx.painter2D;

            // 60 and 30 FPS guide lines.
            p.lineWidth = 1f;
            foreach (var (ms, color) in new[] { (1000f / 60f, new Color(0.3f, 1f, 0.3f, 0.35f)), (1000f / 30f, new Color(1f, 0.6f, 0.2f, 0.35f)) })
            {
                var y = rect.height * (1f - Mathf.Clamp01(ms / graphMaxMs));
                p.strokeColor = color;
                p.BeginPath();
                p.MoveTo(new Vector2(0f, y));
                p.LineTo(new Vector2(rect.width, y));
                p.Stroke();
            }

            p.strokeColor = new Color(1f, 1f, 1f, 0.9f);
            p.lineWidth = 1.5f;
            p.BeginPath();
            for (var i = 0; i < _count; i++)
            {
                var ms = _frameMs[(_head - _count + i + Samples) % Samples];
                var x = rect.width * i / (Samples - 1f);
                var y = rect.height * (1f - Mathf.Clamp01(ms / graphMaxMs));
                if (i == 0) p.MoveTo(new Vector2(x, y));
                else p.LineTo(new Vector2(x, y));
            }

            p.Stroke();
        }
    }
}
#endif
