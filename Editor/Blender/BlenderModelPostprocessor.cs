using System;
using System.Linq;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace StuMillman.Toolkit.Editor.Blender
{
    /// <summary>
    /// Import rules for FBX files in the Blender sync folder: colliders and LOD heights from object names,
    /// and project materials matched by name.
    /// </summary>
    class BlenderModelPostprocessor : AssetPostprocessor
    {
        static readonly string[] CollisionPrefixes = { "UCX_", "UBX_", "USP_", "UCP_", "UMC_" };

        public override uint GetVersion() => 1;

        /// <summary>The collision prefix of an object name, or null.</summary>
        public static string CollisionPrefix(string name) =>
            CollisionPrefixes.FirstOrDefault(p => name.StartsWith(p, StringComparison.OrdinalIgnoreCase));

        void OnPreprocessModel()
        {
            if (!BlenderSyncSettings.instance.IsSynced(assetPath)) return;
            context.DependsOnCustomDependency(BlenderSyncSettings.RulesDependency);

            // Defaults for new files only, so manual changes in the inspector are kept.
            var importer = (ModelImporter)assetImporter;
            if (!importer.importSettingsMissing) return;
            importer.importCameras = false;
            importer.importLights = false;
            importer.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
            importer.materialLocation = ModelImporterMaterialLocation.InPrefab;
        }

        void OnPostprocessModel(GameObject root)
        {
            var settings = BlenderSyncSettings.instance;
            if (!settings.IsSynced(assetPath)) return;

            if (settings.colliders) AddColliders(root);
            if (settings.lods) SetLodHeights(root, settings);
            if (settings.remapMaterials) RemapMaterials(root, settings);
        }

        static void AddColliders(GameObject root)
        {
            foreach (var filter in root.GetComponentsInChildren<MeshFilter>(true))
            {
                var prefix = CollisionPrefix(filter.name);
                var mesh = filter.sharedMesh;
                if (prefix == null || mesh == null) continue;

                var go = filter.gameObject;
                var bounds = mesh.bounds;
                switch (prefix)
                {
                    case "UBX_":
                        var box = go.AddComponent<BoxCollider>();
                        box.center = bounds.center;
                        box.size = bounds.size;
                        break;
                    case "USP_":
                        var sphere = go.AddComponent<SphereCollider>();
                        sphere.center = bounds.center;
                        sphere.radius = Mathf.Max(bounds.extents.x, bounds.extents.y, bounds.extents.z);
                        break;
                    case "UCP_":
                        var size = bounds.size;
                        var axis = size.x > size.y && size.x > size.z ? 0 : size.z > size.y ? 2 : 1;
                        var capsule = go.AddComponent<CapsuleCollider>();
                        capsule.center = bounds.center;
                        capsule.direction = axis;
                        capsule.height = size[axis];
                        capsule.radius = Mathf.Max(size[(axis + 1) % 3], size[(axis + 2) % 3]) * 0.5f;
                        break;
                    default:
                        var collider = go.AddComponent<MeshCollider>();
                        collider.convex = prefix == "UCX_";
                        collider.sharedMesh = mesh;
                        break;
                }

                if (go.TryGetComponent<MeshRenderer>(out var renderer))
                    Object.DestroyImmediate(renderer);
                Object.DestroyImmediate(filter);
            }
        }

        // Unity's importer builds the LODGroup from _LOD0, _LOD1... names. This only sets the heights.
        static void SetLodHeights(GameObject root, BlenderSyncSettings settings)
        {
            var heights = settings.lodHeights ?? Array.Empty<float>();
            foreach (var group in root.GetComponentsInChildren<LODGroup>(true))
            {
                var lods = group.GetLODs();
                var previous = 1f;
                for (var i = 0; i < lods.Length; i++)
                {
                    var height = i == lods.Length - 1 ? settings.cullHeight
                        : i < heights.Length ? heights[i]
                        : previous * 0.5f;
                    // Heights must keep getting smaller.
                    if (height >= previous) height = previous * 0.5f;
                    lods[i].screenRelativeTransitionHeight = height;
                    previous = height;
                }
                group.SetLODs(lods);
            }
        }

        void RemapMaterials(GameObject root, BlenderSyncSettings settings)
        {
            var library = new BlenderMaterials(settings);
            foreach (var renderer in root.GetComponentsInChildren<Renderer>(true))
            {
                var materials = renderer.sharedMaterials;
                for (var i = 0; i < materials.Length; i++)
                {
                    var match = library.Find(materials[i] != null ? materials[i].name : null, out var path);
                    if (match == null) continue;
                    materials[i] = match;
                    context.DependsOnSourceAsset(path);
                }
                renderer.sharedMaterials = materials;
            }
        }
    }
}
