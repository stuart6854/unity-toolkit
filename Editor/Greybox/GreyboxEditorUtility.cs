using System.Collections.Generic;
using System.IO;
using StuMillman.Toolkit.Editor.ProjectSetup;
using StuMillman.Toolkit.Editor.Prototype;
using StuMillman.Toolkit.Greybox;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace StuMillman.Toolkit.Editor.Greybox
{
    /// <summary>
    /// Editor API for greyboxing. Use this from editor scripts and AI agents: it records Undo, places objects
    /// in the open stage (scene or Prefab Mode) and makes sure the prototype materials exist.
    /// <code>
    /// var room = GreyboxEditorUtility.Create(GreyboxShapeType.Room, Vector3.zero, new Vector3(8, 3, 6));
    /// room.openings.Add(GreyboxOpening.Window(2f));
    /// room.Rebuild();
    /// </code>
    /// </summary>
    [InitializeOnLoad]
    public static class GreyboxEditorUtility
    {
        public readonly struct Entry
        {
            public readonly string Label;
            public readonly GreyboxShapeType Type;
            public readonly Vector3? Size;

            public Entry(GreyboxShapeType type, string label = null, Vector3? size = null)
            {
                Type = type;
                Label = label ?? GreyboxShape.NiceName(type);
                Size = size;
            }
        }

        /// <summary>Shapes shown in the Greybox overlay, by group.</summary>
        public static readonly (string Group, Entry[] Entries)[] Groups =
        {
            ("Basics", new Entry[]
            {
                new(GreyboxShapeType.Box), new(GreyboxShapeType.Ramp), new(GreyboxShapeType.Cylinder),
                new(GreyboxShapeType.Cone), new(GreyboxShapeType.Sphere), new(GreyboxShapeType.Capsule),
                new(GreyboxShapeType.Torus),
            }),
            ("Traversal", new Entry[]
            {
                new(GreyboxShapeType.Stairs), new(GreyboxShapeType.SpiralStairs, "Spiral"),
                new(GreyboxShapeType.CurvedRamp, "Curved Ramp"), new(GreyboxShapeType.Arch),
                new(GreyboxShapeType.DoorFrame, "Door Frame"), new(GreyboxShapeType.Pillar),
            }),
            ("Architecture", new Entry[]
            {
                new(GreyboxShapeType.Wall), new(GreyboxShapeType.Floor), new(GreyboxShapeType.Room),
                new(GreyboxShapeType.CornerWall, "Corner"), new(GreyboxShapeType.TWall, "T Wall"),
            }),
            ("Reference", new Entry[]
            {
                new(GreyboxShapeType.ReferenceFigure, "Figure 1.8m"), new(GreyboxShapeType.JumpGauge, "Jump Gauge"),
                new(GreyboxShapeType.Floor, "Grid Floor", new Vector3(50, 0.1f, 50)),
            }),
        };

        static readonly HashSet<GreyboxShape> Pending = new();
        static bool _materialsChecked;

        static GreyboxEditorUtility()
        {
            GreyboxShape.DefaultMaterial = shape => MaterialFor(shape.shape);
            GreyboxShape.DeferRebuild = Defer;
        }

        /// <summary>
        /// Creates a greybox shape with Undo, in the current stage. Position is the pivot in world space;
        /// size null uses the shape's default size. Not selected; set Selection yourself if needed.
        /// </summary>
        public static GreyboxShape Create(GreyboxShapeType type, Vector3 position, Vector3? size = null, float yaw = 0f,
            Transform parent = null)
        {
            EnsurePrototypeMaterials();
            var shape = GreyboxShape.Create(type, position, size, yaw, parent);
            var go = shape.gameObject;
            if (parent == null)
                StageUtility.PlaceGameObjectInCurrentStage(go);
            GameObjectUtility.EnsureUniqueNameForSibling(go);
            Undo.RegisterCreatedObjectUndo(go, $"Create {go.name}");
            return shape;
        }

        /// <summary>Creates a shape where the Scene view is looking, selects it and returns it.</summary>
        public static GreyboxShape CreateAtView(Entry entry, Transform parent = null)
        {
            var shape = Create(entry.Type, SpawnPoint(), entry.Size, 0f, parent);
            if (entry.Size.HasValue) // variants like Grid Floor keep their own name
                shape.gameObject.name = entry.Label;
            Selection.activeGameObject = shape.gameObject;
            return shape;
        }

        /// <summary>Where the Scene view camera is looking: the surface hit, else the ground plane, else the pivot.</summary>
        public static Vector3 SpawnPoint()
        {
            var view = SceneView.lastActiveSceneView;
            if (view == null || view.camera == null) return Vector3.zero;

            var ray = view.camera.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));
            Vector3 point;
            if (Physics.Raycast(ray, out var hit, 500f))
                point = hit.point;
            else if (new Plane(Vector3.up, Vector3.zero).Raycast(ray, out var distance) && distance < 500f)
                point = ray.GetPoint(distance);
            else
                point = view.pivot;

            return GreyboxSettings.SnapPoint(point);
        }

        /// <summary>Prototype material preset used for new shapes of this type.</summary>
        public static string PresetFor(GreyboxShapeType type) => type switch
        {
            GreyboxShapeType.Floor => "Floor",
            GreyboxShapeType.ReferenceFigure or GreyboxShapeType.JumpGauge => "Special",
            _ => "Wall",
        };

        public static Material MaterialFor(GreyboxShapeType type)
        {
            var mat = LoadPreset(PresetFor(type)) ?? LoadPreset("Wall");
            if (mat != null) return mat;
            var pipeline = GraphicsSettings.currentRenderPipeline;
            return pipeline != null ? pipeline.defaultMaterial : null;
        }

        /// <summary>Loads M_Proto_{preset}, creating it from the default colours if missing.</summary>
        public static Material LoadOrCreatePreset(string preset)
        {
            var mat = LoadPreset(preset);
            if (mat != null) return mat;

            foreach (var p in PrototypeMaterialWindow.DefaultSet)
            {
                if (p.name != preset) continue;
                return PrototypeMaterialWindow.Create(p.name, p.color, PrototypeMaterialWindow.Pattern.Grid, 1f, 1f,
                    0.015f, true, 0.2f, overwrite: false);
            }

            return null;
        }

        static Material LoadPreset(string preset) =>
            AssetDatabase.LoadAssetAtPath<Material>($"{PrototypeMaterialWindow.Folder}/M_Proto_{preset}.mat");

        /// <summary>Creates the default prototype material set if the Wall material is missing. Checked once per session.</summary>
        public static void EnsurePrototypeMaterials()
        {
            if (_materialsChecked) return;
            _materialsChecked = true;
            if (LoadPreset("Wall") == null && Shader.Find(PrototypeMaterialWindow.ShaderName) != null)
                PrototypeMaterialWindow.CreateDefaultSet();
        }

        /// <summary>
        /// Saves the shape's current mesh as an asset, points the MeshFilter (and MeshCollider) at it and,
        /// by default, removes the GreyboxShape component. Undoable.
        /// </summary>
        public static Mesh Bake(GreyboxShape shape, bool removeComponent = true)
        {
            if (shape.Mesh == null) shape.Rebuild();

            var s = ProjectSetupSettings.instance;
            var folder = $"Assets/{s.rootFolder}/Art/Models/Greybox".Replace("//", "/");
            Directory.CreateDirectory(folder);
            AssetDatabase.Refresh();

            var mesh = Object.Instantiate(shape.Mesh);
            mesh.hideFlags = HideFlags.None;
            mesh.name = shape.gameObject.name;
            var fileName = NameUtil.ToIdentifier(shape.gameObject.name, "Greybox").TrimStart('_');
            var path = AssetDatabase.GenerateUniqueAssetPath($"{folder}/{fileName}.asset");
            AssetDatabase.CreateAsset(mesh, path);
            AssetDatabase.SaveAssets();

            var filter = shape.GetComponent<MeshFilter>();
            Undo.RecordObject(filter, "Bake Greybox");
            filter.sharedMesh = mesh;

            var meshCollider = shape.GetComponent<MeshCollider>();
            if (meshCollider != null && meshCollider.sharedMesh == shape.Mesh)
            {
                Undo.RecordObject(meshCollider, "Bake Greybox");
                meshCollider.sharedMesh = mesh;
            }

            if (removeComponent)
                Undo.DestroyObjectImmediate(shape);

            Debug.Log($"[Toolkit] Baked greybox mesh to {path}.", mesh);
            return mesh;
        }

        static void Defer(GreyboxShape shape)
        {
            if (Pending.Count == 0)
                EditorApplication.delayCall += FlushPending;
            Pending.Add(shape);
        }

        static void FlushPending()
        {
            var shapes = new List<GreyboxShape>(Pending);
            Pending.Clear();
            foreach (var shape in shapes)
            {
                if (shape != null && shape.isActiveAndEnabled)
                    shape.Rebuild();
            }

            SceneView.RepaintAll();
        }
    }
}
