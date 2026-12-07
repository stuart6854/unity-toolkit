using UnityEditor;
using UnityEditor.Overlays;
using UnityEngine;
using UnityEngine.UIElements;

namespace StuMillman.Toolkit.Editor.Greybox
{
    /// <summary>
    /// Scene view palette of greybox shapes plus snap settings. Open with Tools > Toolkit > Greybox Palette
    /// or the Scene view's Overlays menu.
    /// </summary>
    [Overlay(typeof(SceneView), Id, "Greybox", false)]
    public class GreyboxOverlay : Overlay
    {
        public const string Id = "stumillman-toolkit-greybox";

        public override VisualElement CreatePanelContent()
        {
            var root = new VisualElement();
            root.style.width = 236;

            foreach (var (group, entries) in GreyboxEditorUtility.Groups)
            {
                var title = new Label(group);
                title.style.unityFontStyleAndWeight = FontStyle.Bold;
                title.style.marginTop = 4;
                title.style.marginLeft = 2;
                root.Add(title);

                var row = new VisualElement();
                row.style.flexDirection = FlexDirection.Row;
                row.style.flexWrap = Wrap.Wrap;
                foreach (var entry in entries)
                {
                    var e = entry;
                    var button = new Button(() => GreyboxEditorUtility.CreateAtView(e)) { text = e.Label };
                    button.tooltip = $"Create {e.Label} where the Scene view is looking.";
                    button.style.fontSize = 11;
                    button.style.marginLeft = button.style.marginRight = 1;
                    button.style.marginTop = button.style.marginBottom = 1;
                    row.Add(button);
                }

                root.Add(row);
            }

            var snapRow = new VisualElement();
            snapRow.style.flexDirection = FlexDirection.Row;
            snapRow.style.marginTop = 6;

            var snap = new Toggle("Snap") { value = GreyboxSettings.SnapEnabled };
            snap.labelElement.style.minWidth = 34;
            snap.RegisterValueChangedCallback(e => GreyboxSettings.SnapEnabled = e.newValue);
            snapRow.Add(snap);

            var snapSize = new FloatField { value = GreyboxSettings.SnapSize, tooltip = "Snap increment (metres)." };
            snapSize.style.width = 50;
            snapSize.RegisterValueChangedCallback(e => GreyboxSettings.SnapSize = e.newValue);
            snapRow.Add(snapSize);
            snapRow.Add(new Label("m") { style = { unityTextAlign = TextAnchor.MiddleLeft } });

            var handles = new Toggle("Handles") { value = GreyboxSettings.HandlesEnabled, tooltip = "Show resize handles." };
            handles.labelElement.style.minWidth = 50;
            handles.style.marginLeft = 10;
            handles.RegisterValueChangedCallback(e =>
            {
                GreyboxSettings.HandlesEnabled = e.newValue;
                SceneView.RepaintAll();
            });
            snapRow.Add(handles);

            root.Add(snapRow);
            return root;
        }
    }
}
