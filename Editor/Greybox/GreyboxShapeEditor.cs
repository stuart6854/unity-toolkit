using System.Collections.Generic;
using StuMillman.Toolkit.Editor.Prototype;
using StuMillman.Toolkit.Greybox;
using UnityEditor;
using UnityEngine;

namespace StuMillman.Toolkit.Editor.Greybox
{
    /// <summary>Inspector for <see cref="GreyboxShape"/> (only relevant fields) and Scene view resize handles.</summary>
    [CustomEditor(typeof(GreyboxShape)), CanEditMultipleObjects]
    class GreyboxShapeEditor : UnityEditor.Editor
    {
        SerializedProperty _size, _segments, _steps, _thickness, _innerRadius, _angle, _capped, _openings, _collider;

        static readonly Dictionary<GreyboxShapeType, string> SizeHelp = new()
        {
            { GreyboxShapeType.Box, "Size: width, height, depth." },
            { GreyboxShapeType.Ramp, "Size: width, height, length. Rises towards +Z." },
            { GreyboxShapeType.Cylinder, "Size: diameter X, height, diameter Z." },
            { GreyboxShapeType.Cone, "Size: base diameter X, height, base diameter Z." },
            { GreyboxShapeType.Sphere, "Size: diameters X, Y, Z." },
            { GreyboxShapeType.Capsule, "Size: diameter X, height, diameter Z." },
            { GreyboxShapeType.Torus, "Size: outer diameter X, tube height, outer diameter Z. Thickness = tube width." },
            { GreyboxShapeType.Stairs, "Size: width, total height, total length. Rises towards +Z." },
            { GreyboxShapeType.SpiralStairs, "Pivot at the centre. Size X = outer diameter, Y = total height (Z unused)." },
            { GreyboxShapeType.CurvedRamp, "Pivot at the centre of the curve. Size X = outer diameter, Y = rise (Z unused)." },
            { GreyboxShapeType.Arch, "Size: outer width, height, depth. Thickness = leg and band width." },
            { GreyboxShapeType.DoorFrame, "Size: outer width, height, depth. Thickness = post and lintel width." },
            { GreyboxShapeType.Pillar, "Size: shaft width, height, shaft depth." },
            { GreyboxShapeType.Wall, "Size: length (X), height, thickness (Z). Openings are doors/windows." },
            { GreyboxShapeType.Floor, "Pivot on the top surface. Size: width, thickness (down), depth." },
            { GreyboxShapeType.Room, "Pivot on the floor. Size: outer width, wall height, outer depth. Openings go in the -Z wall." },
            { GreyboxShapeType.CornerWall, "Pivot at the outer corner. Size: X length, height, Z length." },
            { GreyboxShapeType.TWall, "Size: main wall length (X), height, total depth (+Z)." },
            { GreyboxShapeType.ReferenceFigure, "1.8 m figure; the visor points forward (+Z)." },
            { GreyboxShapeType.JumpGauge, "Size: total length, tallest block, depth. Steps = number of blocks." },
        };

        void OnEnable()
        {
            _size = serializedObject.FindProperty(nameof(GreyboxShape.size));
            _segments = serializedObject.FindProperty(nameof(GreyboxShape.segments));
            _steps = serializedObject.FindProperty(nameof(GreyboxShape.steps));
            _thickness = serializedObject.FindProperty(nameof(GreyboxShape.thickness));
            _innerRadius = serializedObject.FindProperty(nameof(GreyboxShape.innerRadius));
            _angle = serializedObject.FindProperty(nameof(GreyboxShape.angle));
            _capped = serializedObject.FindProperty(nameof(GreyboxShape.capped));
            _openings = serializedObject.FindProperty(nameof(GreyboxShape.openings));
            _collider = serializedObject.FindProperty(nameof(GreyboxShape.generateCollider));
        }

        public override void OnInspectorGUI()
        {
            serializedObject.Update();
            var first = (GreyboxShape)target;
            var mixed = serializedObject.FindProperty(nameof(GreyboxShape.shape)).hasMultipleDifferentValues;

            // Changing the shape applies that shape's defaults, since sizes mean different things per shape.
            EditorGUI.showMixedValue = mixed;
            EditorGUI.BeginChangeCheck();
            var newType = (GreyboxShapeType)EditorGUILayout.EnumPopup("Shape", first.shape);
            EditorGUI.showMixedValue = false;
            if (EditorGUI.EndChangeCheck())
            {
                Undo.RecordObjects(targets, "Change Greybox Shape");
                foreach (var t in targets)
                {
                    var shape = (GreyboxShape)t;
                    shape.ApplyDefaults(newType);
                    shape.gameObject.name = GreyboxShape.NiceName(newType);
                    EditorUtility.SetDirty(shape);
                }

                serializedObject.Update();
                mixed = false;
            }

            var type = first.shape;
            if (!mixed && SizeHelp.TryGetValue(type, out var help))
                EditorGUILayout.HelpBox(help, MessageType.None);

            EditorGUILayout.PropertyField(_size);
            if (mixed || Uses(type, _segments)) EditorGUILayout.PropertyField(_segments);
            if (mixed || Uses(type, _steps)) EditorGUILayout.PropertyField(_steps);
            if (mixed || Uses(type, _thickness)) EditorGUILayout.PropertyField(_thickness);
            if (mixed || Uses(type, _innerRadius)) EditorGUILayout.PropertyField(_innerRadius);
            if (mixed || Uses(type, _angle)) EditorGUILayout.PropertyField(_angle);
            if (mixed || Uses(type, _capped)) EditorGUILayout.PropertyField(_capped, new GUIContent("Ceiling"));
            if (mixed || Uses(type, _openings))
            {
                EditorGUILayout.PropertyField(_openings, true);
                using (new EditorGUILayout.HorizontalScope())
                {
                    GUILayout.FlexibleSpace();
                    if (GUILayout.Button("+ Door", EditorStyles.miniButtonLeft)) AddOpening(GreyboxOpening.Door());
                    if (GUILayout.Button("+ Window", EditorStyles.miniButtonRight)) AddOpening(GreyboxOpening.Window());
                }
            }

            EditorGUILayout.PropertyField(_collider);
            serializedObject.ApplyModifiedProperties();

            EditorGUILayout.Space();
            DrawMaterialRow();

            EditorGUILayout.Space();
            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button(new GUIContent("Snap Size", $"Round the size to {GreyboxSettings.SnapSize} m.")))
                {
                    Undo.RecordObjects(targets, "Snap Greybox Size");
                    foreach (var t in targets)
                    {
                        var shape = (GreyboxShape)t;
                        var step = GreyboxSettings.SnapSize;
                        shape.size = new Vector3(Snap(shape.size.x, step), Snap(shape.size.y, step), Snap(shape.size.z, step));
                        shape.Rebuild();
                        EditorUtility.SetDirty(shape);
                    }
                }

                if (GUILayout.Button(new GUIContent("Bake to Mesh Asset",
                        "Save the mesh as an asset and remove this component. Use when the shape is final.")))
                {
                    foreach (var t in targets)
                        GreyboxEditorUtility.Bake((GreyboxShape)t);
                    GUIUtility.ExitGUI();
                }
            }
        }

        static float Snap(float value, float step) => Mathf.Max(step, Mathf.Round(value / step) * step);

        static bool Uses(GreyboxShapeType type, SerializedProperty property)
        {
            switch (property.name)
            {
                case nameof(GreyboxShape.segments):
                    return type is GreyboxShapeType.Cylinder or GreyboxShapeType.Cone or GreyboxShapeType.Sphere
                        or GreyboxShapeType.Capsule or GreyboxShapeType.Torus or GreyboxShapeType.Arch
                        or GreyboxShapeType.ReferenceFigure;
                case nameof(GreyboxShape.steps):
                    return type is GreyboxShapeType.Stairs or GreyboxShapeType.SpiralStairs or GreyboxShapeType.JumpGauge;
                case nameof(GreyboxShape.thickness):
                    return type is GreyboxShapeType.Torus or GreyboxShapeType.Arch or GreyboxShapeType.DoorFrame
                        or GreyboxShapeType.Room or GreyboxShapeType.CornerWall or GreyboxShapeType.TWall;
                case nameof(GreyboxShape.innerRadius):
                case nameof(GreyboxShape.angle):
                    return type is GreyboxShapeType.SpiralStairs or GreyboxShapeType.CurvedRamp;
                case nameof(GreyboxShape.capped):
                    return type is GreyboxShapeType.Room;
                case nameof(GreyboxShape.openings):
                    return type is GreyboxShapeType.Wall or GreyboxShapeType.Room;
                default:
                    return true;
            }
        }

        void AddOpening(GreyboxOpening opening)
        {
            Undo.RecordObjects(targets, "Add Opening");
            foreach (var t in targets)
            {
                var shape = (GreyboxShape)t;
                shape.openings.Add(opening);
                shape.Rebuild();
                EditorUtility.SetDirty(shape);
            }

            serializedObject.Update();
        }

        void DrawMaterialRow()
        {
            EditorGUILayout.LabelField("Material", EditorStyles.boldLabel);
            using (new EditorGUILayout.HorizontalScope())
            {
                foreach (var preset in PrototypeMaterialWindow.DefaultSet)
                {
                    var previous = GUI.backgroundColor;
                    GUI.backgroundColor = preset.color;
                    if (GUILayout.Button(new GUIContent(" ", preset.name), GUILayout.Height(18)))
                        AssignMaterial(preset.name);
                    GUI.backgroundColor = previous;
                }
            }
        }

        void AssignMaterial(string preset)
        {
            var mat = GreyboxEditorUtility.LoadOrCreatePreset(preset);
            if (mat == null)
            {
                Debug.LogWarning($"[Toolkit] Couldn't load or create prototype material '{preset}'. Is URP installed?");
                return;
            }

            foreach (var t in targets)
            {
                var r = ((GreyboxShape)t).GetComponent<MeshRenderer>();
                Undo.RecordObject(r, "Assign Greybox Material");
                r.sharedMaterial = mat;
            }
        }

        // ---------- Scene view handles ----------

        static readonly Vector3[] Axes = { Vector3.right, Vector3.up, Vector3.forward };

        void OnSceneGUI()
        {
            if (!GreyboxSettings.HandlesEnabled) return;
            var shape = (GreyboxShape)target;
            if (shape == null || !shape.isActiveAndEnabled) return;

            var tr = shape.transform;
            var size = shape.size;
            var f = GreyboxShape.PivotFraction(shape.shape);
            var min = -Vector3.Scale(f, size);
            var max = min + size;
            var centre = (min + max) * 0.5f;

            for (var axis = 0; axis < 3; axis++)
            {
                if (!AxisEnabled(shape.shape, axis)) continue;
                Handles.color = axis == 0 ? Handles.xAxisColor : axis == 1 ? Handles.yAxisColor : Handles.zAxisColor;

                for (var side = 0; side < 2; side++)
                {
                    var positive = side == 1;
                    var local = centre;
                    local[axis] = positive ? max[axis] : min[axis];
                    var world = tr.TransformPoint(local);
                    var dir = tr.TransformDirection(positive ? Axes[axis] : -Axes[axis]).normalized;
                    var handleSize = HandleUtility.GetHandleSize(world) * 0.08f;

                    EditorGUI.BeginChangeCheck();
                    var moved = Handles.Slider(world, dir, handleSize, Handles.CubeHandleCap, 0f);
                    if (!EditorGUI.EndChangeCheck()) continue;

                    var scale = Mathf.Abs(tr.lossyScale[axis]);
                    if (scale < 1e-5f) continue;

                    var grow = Vector3.Dot(moved - world, dir) / scale;
                    var length = Mathf.Max(0.05f, GreyboxSettings.SnapLength(size[axis] + grow));
                    var delta = length - size[axis];
                    if (Mathf.Abs(delta) < 1e-6f) continue;

                    Undo.RecordObjects(new Object[] { shape, tr }, "Resize Greybox");
                    var newSize = size;
                    newSize[axis] = length;
                    shape.size = newSize;

                    // Keep the opposite face where it is.
                    var shift = positive ? f[axis] * delta : -(1f - f[axis]) * delta;
                    tr.position += tr.TransformVector(Axes[axis] * shift);
                    shape.Rebuild();
                    EditorUtility.SetDirty(shape);
                    return;
                }
            }
        }

        static bool AxisEnabled(GreyboxShapeType type, int axis) =>
            type is not (GreyboxShapeType.SpiralStairs or GreyboxShapeType.CurvedRamp) || axis == 1;
    }
}
