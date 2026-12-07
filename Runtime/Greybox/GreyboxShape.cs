using System;
using System.Collections.Generic;
using UnityEngine;

namespace StuMillman.Toolkit.Greybox
{
    /// <summary>
    /// Parametric greybox shape. The mesh is generated from the fields below whenever they change, and is not
    /// saved into the scene, so the scene only stores these values. Change fields from code, then call
    /// <see cref="Rebuild"/> (or use <see cref="Create"/>).
    /// </summary>
    [ExecuteAlways]
    [DisallowMultipleComponent]
    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
    [AddComponentMenu("Toolkit/Greybox Shape")]
    public class GreyboxShape : MonoBehaviour
    {
        [Tooltip("Which shape to generate.")]
        public GreyboxShapeType shape = GreyboxShapeType.Box;

        [Tooltip("Size in metres. What each axis means depends on the shape (see GreyboxShapeType).")]
        public Vector3 size = Vector3.one;

        [Tooltip("Round shapes: segments around the circumference.")]
        [Range(3, 128)] public int segments = 24;

        [Tooltip("Stairs, Spiral Stairs, Jump Gauge: number of steps/blocks.")]
        [Range(1, 256)] public int steps = 8;

        [Tooltip("Wall/post/tube thickness in metres (Torus, Arch, Door Frame, Room, Corner Wall, T Wall).")]
        [Min(0.01f)] public float thickness = 0.2f;

        [Tooltip("Spiral Stairs, Curved Ramp: radius of the open centre, in metres.")]
        [Min(0f)] public float innerRadius = 0.5f;

        [Tooltip("Spiral Stairs, Curved Ramp: how far round the shape turns, in degrees.")]
        [Range(10f, 1080f)] public float angle = 90f;

        [Tooltip("Room: add a ceiling.")]
        public bool capped;

        [Tooltip("Wall, Room (-Z wall): doors and windows.")]
        public List<GreyboxOpening> openings = new();

        [Tooltip("Add and update a collider: BoxCollider for Box and Floor, MeshCollider otherwise.")]
        public bool generateCollider = true;

        [SerializeField, HideInInspector] Collider _collider;

        [NonSerialized] Mesh _mesh;
        [NonSerialized] GreyboxMeshBuilder _builder;

        /// <summary>Set by the editor to give new shapes a prototype material.</summary>
        internal static Func<GreyboxShape, Material> DefaultMaterial;

#if UNITY_EDITOR
        /// <summary>Set by the editor. Runs a rebuild outside OnValidate (components can't be added there).</summary>
        internal static Action<GreyboxShape> DeferRebuild;
#endif

        /// <summary>The generated mesh (not an asset). Null until the shape is enabled.</summary>
        public Mesh Mesh => _mesh;

        /// <summary>
        /// Where the pivot sits inside the size box, per axis: 0 = minimum, 0.5 = centre, 1 = maximum.
        /// Most shapes are (0.5, 0, 0.5): bottom centre.
        /// </summary>
        public static Vector3 PivotFraction(GreyboxShapeType type) => GreyboxMeshes.PivotFraction(type);

        /// <summary>The shape's size box in local space (pivot at the origin).</summary>
        public Bounds LocalBounds
        {
            get
            {
                var f = PivotFraction(shape);
                var min = -Vector3.Scale(f, size);
                return new Bounds(min + size / 2, size);
            }
        }

        /// <summary>
        /// Creates a greybox shape GameObject with the shape's default settings.
        /// </summary>
        /// <param name="shape">Shape to create.</param>
        /// <param name="position">World position of the pivot.</param>
        /// <param name="size">Size in metres, or null for the shape's default size.</param>
        /// <param name="yaw">Rotation around Y in degrees.</param>
        /// <param name="parent">Optional parent.</param>
        public static GreyboxShape Create(GreyboxShapeType shape, Vector3 position, Vector3? size = null, float yaw = 0f,
            Transform parent = null)
        {
            var go = new GameObject(NiceName(shape));
            go.transform.SetParent(parent, false);
            go.transform.SetPositionAndRotation(position, Quaternion.Euler(0f, yaw, 0f));

            go.SetActive(false); // configure before OnEnable builds the mesh
            var s = go.AddComponent<GreyboxShape>();
            s.ApplyDefaults(shape);
            if (size.HasValue) s.size = size.Value;
            go.SetActive(true);
            return s;
        }

        /// <summary>Resets every field to the defaults for <paramref name="type"/> and rebuilds if enabled.</summary>
        public void ApplyDefaults(GreyboxShapeType type)
        {
            shape = type;
            segments = 24;
            steps = 8;
            thickness = 0.2f;
            innerRadius = 0.5f;
            angle = 90f;
            capped = false;
            openings = new List<GreyboxOpening>();

            switch (type)
            {
                case GreyboxShapeType.Box: size = new Vector3(1, 1, 1); break;
                case GreyboxShapeType.Ramp: size = new Vector3(2, 1, 3); break;
                case GreyboxShapeType.Cylinder: size = new Vector3(1, 2, 1); break;
                case GreyboxShapeType.Cone: size = new Vector3(1, 1.5f, 1); break;
                case GreyboxShapeType.Sphere: size = new Vector3(1, 1, 1); break;
                case GreyboxShapeType.Capsule: size = new Vector3(1, 2, 1); break;
                case GreyboxShapeType.Torus: size = new Vector3(2, 0.4f, 2); thickness = 0.4f; break;
                case GreyboxShapeType.Stairs: size = new Vector3(2, 1.5f, 3); steps = 8; break;
                case GreyboxShapeType.SpiralStairs: size = new Vector3(4, 3, 4); steps = 16; angle = 360f; innerRadius = 0.5f; break;
                case GreyboxShapeType.CurvedRamp: size = new Vector3(8, 1, 8); angle = 90f; innerRadius = 2f; break;
                case GreyboxShapeType.Arch: size = new Vector3(3, 3.5f, 0.5f); thickness = 0.4f; break;
                case GreyboxShapeType.DoorFrame: size = new Vector3(1.4f, 2.4f, 0.3f); thickness = 0.2f; break;
                case GreyboxShapeType.Pillar: size = new Vector3(0.5f, 3, 0.5f); break;
                case GreyboxShapeType.Wall: size = new Vector3(4, 3, 0.2f); break;
                case GreyboxShapeType.Floor: size = new Vector3(10, 0.2f, 10); break;
                case GreyboxShapeType.Room:
                    size = new Vector3(6, 3, 6);
                    openings.Add(GreyboxOpening.Door());
                    break;
                case GreyboxShapeType.CornerWall: size = new Vector3(3, 3, 3); break;
                case GreyboxShapeType.TWall: size = new Vector3(4, 3, 2); break;
                case GreyboxShapeType.ReferenceFigure: size = new Vector3(0.5f, 1.8f, 0.5f); break;
                case GreyboxShapeType.JumpGauge: size = new Vector3(4, 2, 0.5f); steps = 8; break;
                default: size = Vector3.one; break;
            }

            if (isActiveAndEnabled) Rebuild();
        }

        /// <summary>"SpiralStairs" -> "Spiral Stairs".</summary>
        public static string NiceName(GreyboxShapeType type)
        {
            var name = type.ToString();
            var sb = new System.Text.StringBuilder(name.Length + 4);
            for (var i = 0; i < name.Length; i++)
            {
                if (i > 0 && char.IsUpper(name[i]) && !char.IsUpper(name[i - 1])) sb.Append(' ');
                sb.Append(name[i]);
            }

            return sb.ToString();
        }

        /// <summary>Regenerates the mesh and collider from the current fields.</summary>
        public void Rebuild()
        {
            if (_mesh == null)
            {
                _mesh = new Mesh { hideFlags = HideFlags.DontSave };
                _mesh.MarkDynamic();
            }

            _mesh.name = $"Greybox {shape}";
            _builder ??= new GreyboxMeshBuilder();
            _builder.Clear();
            GreyboxMeshes.Build(this, _builder);
            _builder.ApplyTo(_mesh);

            GetComponent<MeshFilter>().sharedMesh = _mesh;

            var meshRenderer = GetComponent<MeshRenderer>();
            if (meshRenderer.sharedMaterial == null && DefaultMaterial != null)
                meshRenderer.sharedMaterial = DefaultMaterial(this);

            UpdateCollider();
        }

        void UpdateCollider()
        {
            if (!generateCollider)
            {
                if (_collider != null) DestroySafe(_collider);
                _collider = null;
                return;
            }

            if (GreyboxMeshes.UsesBoxCollider(shape))
            {
                if (_collider is not BoxCollider box)
                {
                    if (_collider != null) DestroySafe(_collider);
                    box = gameObject.AddComponent<BoxCollider>();
                    _collider = box;
                }

                var bounds = LocalBounds;
                box.center = bounds.center;
                box.size = bounds.size;
            }
            else
            {
                if (_collider is not MeshCollider meshCollider)
                {
                    if (_collider != null) DestroySafe(_collider);
                    meshCollider = gameObject.AddComponent<MeshCollider>();
                    _collider = meshCollider;
                }

                meshCollider.sharedMesh = null; // force the collider to pick up the new geometry
                meshCollider.sharedMesh = _mesh;
            }
        }

        void OnEnable() => Rebuild();

        void OnValidate()
        {
            if (!isActiveAndEnabled) return;
#if UNITY_EDITOR
            if (DeferRebuild != null)
            {
                DeferRebuild(this);
                return;
            }
#endif
            if (_mesh != null) Rebuild();
        }

        void OnDestroy()
        {
            if (_mesh == null) return;
            var filter = GetComponent<MeshFilter>();
            if (filter != null && filter.sharedMesh == _mesh) filter.sharedMesh = null;
            DestroySafe(_mesh);
            _mesh = null;
        }

        static void DestroySafe(UnityEngine.Object obj)
        {
            if (Application.isPlaying) Destroy(obj);
            else DestroyImmediate(obj);
        }
    }
}
