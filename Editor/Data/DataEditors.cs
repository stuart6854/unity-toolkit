using StuMillman.Toolkit.Data;
using UnityEditor;
using UnityEngine;

namespace StuMillman.Toolkit.Editor.Data
{
    /// <summary>Variables: shows the live value in Play Mode, with a Reset button.</summary>
    [CustomEditor(typeof(VariableBase), true)]
    class VariableEditor : UnityEditor.Editor
    {
        public override bool RequiresConstantRepaint() => Application.isPlaying;

        public override void OnInspectorGUI()
        {
            DrawDefaultInspector();
            if (!Application.isPlaying) return;

            var variable = (VariableBase)target;
            EditorGUILayout.Space();
            using (new EditorGUILayout.HorizontalScope())
            {
                EditorGUILayout.LabelField("Current Value", variable.BoxedValue?.ToString() ?? "null", EditorStyles.boldLabel);
                if (GUILayout.Button("Reset", GUILayout.Width(60))) variable.ResetValue();
            }
        }
    }

    /// <summary>Events: listener count, and a Raise button for parameterless events in Play Mode.</summary>
    [CustomEditor(typeof(GameEventBase), true)]
    class GameEventEditor : UnityEditor.Editor
    {
        public override bool RequiresConstantRepaint() => Application.isPlaying;

        public override void OnInspectorGUI()
        {
            DrawDefaultInspector();
            var e = (GameEventBase)target;
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Code listeners", e.ListenerCount.ToString());

            if (e is GameEvent gameEvent)
            {
                using (new EditorGUI.DisabledScope(!Application.isPlaying))
                {
                    if (GUILayout.Button(Application.isPlaying ? "Raise" : "Raise (Play Mode only)"))
                        gameEvent.Raise();
                }
            }
        }
    }

    /// <summary>Runtime sets: lists the current members in Play Mode.</summary>
    [CustomEditor(typeof(GameObjectSet))]
    class GameObjectSetEditor : UnityEditor.Editor
    {
        public override bool RequiresConstantRepaint() => Application.isPlaying;

        public override void OnInspectorGUI()
        {
            DrawDefaultInspector();
            var set = (GameObjectSet)target;
            EditorGUILayout.Space();
            EditorGUILayout.LabelField($"Members ({set.Count})", EditorStyles.boldLabel);
            using (new EditorGUI.DisabledScope(true))
            {
                foreach (var item in set.Items)
                    EditorGUILayout.ObjectField(item, typeof(GameObject), true);
            }
        }
    }

    /// <summary>FloatReference etc: a dropdown to pick Constant or Variable, then the matching field on one line.</summary>
    [CustomPropertyDrawer(typeof(ReferenceBase), true)]
    class ReferenceDrawer : PropertyDrawer
    {
        static readonly string[] Options = { "Constant", "Variable" };
        static GUIStyle _popupStyle;

        public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
        {
            _popupStyle ??= new GUIStyle(GUI.skin.GetStyle("PaneOptions")) { imagePosition = ImagePosition.ImageOnly };

            label = EditorGUI.BeginProperty(position, label, property);
            position = EditorGUI.PrefixLabel(position, label);

            var useConstant = property.FindPropertyRelative(nameof(ReferenceBase.useConstant));
            var constant = property.FindPropertyRelative("constant");
            var variable = property.FindPropertyRelative("variable");

            var buttonRect = new Rect(position.x, position.y + 2f, 18f, position.height);
            position.xMin += 20f;

            var indent = EditorGUI.indentLevel;
            EditorGUI.indentLevel = 0;

            var index = EditorGUI.Popup(buttonRect, useConstant.boolValue ? 0 : 1, Options, _popupStyle);
            useConstant.boolValue = index == 0;
            EditorGUI.PropertyField(position, useConstant.boolValue ? constant : variable, GUIContent.none);

            EditorGUI.indentLevel = indent;
            EditorGUI.EndProperty();
        }

        public override float GetPropertyHeight(SerializedProperty property, GUIContent label)
        {
            var useConstant = property.FindPropertyRelative(nameof(ReferenceBase.useConstant));
            var field = property.FindPropertyRelative(useConstant.boolValue ? "constant" : "variable");
            return field != null ? EditorGUI.GetPropertyHeight(field, GUIContent.none) : EditorGUIUtility.singleLineHeight;
        }
    }
}
