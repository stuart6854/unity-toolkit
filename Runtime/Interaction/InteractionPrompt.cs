#if TOOLKIT_UITOOLKIT
using StuMillman.Toolkit.UI;
using UnityEngine;
using UnityEngine.UIElements;
#if TOOLKIT_INPUTSYSTEM && ENABLE_INPUT_SYSTEM
using StuMillman.Toolkit.Input;
#endif

namespace StuMillman.Toolkit.Interaction
{
    /// <summary>On-screen "[E] Open" prompt with a hold ring, driven by <see cref="Interactor"/>. Uses input prompt icons when available.</summary>
    public static class InteractionPrompt
    {
        /// <summary>Vertical position as a fraction of the screen height.</summary>
        public static float ScreenY = 0.62f;

        static VisualElement _root;
        static VisualElement _ring;
        static float _progress;
        static string _shown;
#if TOOLKIT_INPUTSYSTEM && ENABLE_INPUT_SYSTEM
        static InputPromptElement _prompt;
#else
        static Label _prompt;
#endif

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            _root = null;
            _ring = null;
            _prompt = null;
            _shown = null;
            _progress = 0f;
        }

        public static void Update(Interactor interactor)
        {
            var target = interactor.Target;
            if (target == null)
            {
                Hide(interactor);
                return;
            }

            Ensure();
            _root.style.display = DisplayStyle.Flex;

            var text = target.PromptText;
#if TOOLKIT_INPUTSYSTEM && ENABLE_INPUT_SYSTEM
            var template = $"{{{interactor.promptActionName}}} {text}";
            if (template != _shown)
            {
                _shown = template;
                var action = interactor.interactAction != null ? interactor.interactAction.action : null;
                if (action?.actionMap?.asset != null) _prompt.Actions = action.actionMap.asset;
                _prompt.Template = template;
            }
#else
            var label = $"[{interactor.interactKey}] {text}";
            if (label != _shown)
            {
                _shown = label;
                _prompt.text = label;
            }
#endif

            var hold = target.holdDuration > 0f;
            _ring.style.display = hold ? DisplayStyle.Flex : DisplayStyle.None;
            if (hold && !Mathf.Approximately(_progress, interactor.HoldProgress))
            {
                _progress = interactor.HoldProgress;
                _ring.MarkDirtyRepaint();
            }
        }

        public static void Hide(Interactor interactor)
        {
            if (_root != null) _root.style.display = DisplayStyle.None;
        }

        static void Ensure()
        {
            if (_root != null && _root.panel != null) return;

            _root = new VisualElement { name = "interaction-prompt", pickingMode = PickingMode.Ignore };
            var s = _root.style;
            s.position = Position.Absolute;
            s.left = 0;
            s.right = 0;
            s.top = Length.Percent(ScreenY * 100f);
            s.flexDirection = FlexDirection.Row;
            s.justifyContent = Justify.Center;
            s.alignItems = Align.Center;

            var box = new VisualElement { pickingMode = PickingMode.Ignore };
            box.style.flexDirection = FlexDirection.Row;
            box.style.alignItems = Align.Center;
            box.style.backgroundColor = new Color(0f, 0f, 0f, 0.55f);
            box.style.paddingLeft = box.style.paddingRight = 14;
            box.style.paddingTop = box.style.paddingBottom = 6;
            box.style.borderTopLeftRadius = box.style.borderTopRightRadius =
                box.style.borderBottomLeftRadius = box.style.borderBottomRightRadius = 6;
            _root.Add(box);

#if TOOLKIT_INPUTSYSTEM && ENABLE_INPUT_SYSTEM
            _prompt = new InputPromptElement { pickingMode = PickingMode.Ignore };
#else
            _prompt = new Label { pickingMode = PickingMode.Ignore };
#endif
            _prompt.style.color = Color.white;
            _prompt.style.fontSize = 22;
            box.Add(_prompt);

            _ring = new VisualElement { pickingMode = PickingMode.Ignore };
            _ring.style.width = 26;
            _ring.style.height = 26;
            _ring.style.marginLeft = 10;
            _ring.generateVisualContent += DrawRing;
            box.Add(_ring);

            _shown = null;
            RuntimeOverlay.Layer("toolkit-interaction", 20).Add(_root);
        }

        static void DrawRing(MeshGenerationContext ctx)
        {
            var rect = _ring.contentRect;
            var center = rect.center;
            var radius = Mathf.Min(rect.width, rect.height) * 0.5f - 3f;
            var p = ctx.painter2D;
            p.lineWidth = 4f;

            p.strokeColor = new Color(1f, 1f, 1f, 0.25f);
            p.BeginPath();
            p.Arc(center, radius, Angle.Degrees(0f), Angle.Degrees(360f));
            p.Stroke();

            if (_progress <= 0f) return;
            p.strokeColor = Color.white;
            p.lineCap = LineCap.Round;
            p.BeginPath();
            p.Arc(center, radius, Angle.Degrees(-90f), Angle.Degrees(-90f + 360f * Mathf.Clamp01(_progress)));
            p.Stroke();
        }
    }
}
#endif
