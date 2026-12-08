using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using StuMillman.Toolkit.Editor.ProjectSetup;
using StuMillman.Toolkit.Effects;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
#if TOOLKIT_URP
using UnityEngine.Rendering.Universal;
#endif

namespace StuMillman.Toolkit.Editor.VFX
{
    /// <summary>
    /// Creates everything <see cref="Impacts"/> needs: weapon, impact and blood effects, decal prefabs,
    /// the URP Decal renderer feature and Resources/ImpactLibrary.asset.
    /// </summary>
    public static class ImpactKit
    {
        public const string DecalShaderName = "Shader Graphs/Decal";

        /// <summary>Effects from the VFX Library used by the kit.</summary>
        public static readonly string[] EffectNames =
        {
            "MuzzleFlashLarge", "ShellEject", "BulletTracer", "BarrelSmoke", "Explosion",
            "Impact_Concrete", "Impact_Metal", "Impact_Wood", "Impact_Dirt", "Impact_Water", "Impact_Glass",
            "BloodHit", "BloodSpray",
        };

        static ProjectSetupSettings Settings => ProjectSetupSettings.instance;
        static string DecalPrefabFolder => $"{VfxLibraryWindow.Folder}/Decals";
        static string DecalMaterialFolder => $"Assets/{Settings.rootFolder}/Art/Materials/Decals".Replace("//", "/");
        public static string LibraryPath => $"Assets/{Settings.rootFolder}/Resources/{ImpactLibrary.ResourcesPath}.asset".Replace("//", "/");

        [MenuItem("Tools/Toolkit/Create Impact Kit", priority = 3)]
        static void CreateFromMenu() => Create(VfxLibrary.DefaultBlood, overwrite: false);

        /// <summary>
        /// Creates (or fills in) the impact kit. With <paramref name="overwrite"/>, existing effects, decal textures
        /// and library references are regenerated (use it to apply a new blood colour).
        /// </summary>
        public static ImpactLibrary Create(Color blood, bool overwrite)
        {
            var effects = VfxLibrary.All.Where(e => EffectNames.Contains(e.Name));
            if (!VfxLibraryWindow.Create(effects, false, Color.white, overwrite, blood))
                return null;

            GameObject Fx(string name) => AssetDatabase.LoadAssetAtPath<GameObject>(VfxLibraryWindow.PathFor(name));

            GameObject hole = null, scorch = null, splat = null;
#if TOOLKIT_URP
            hole = DecalPrefab("Decal_BulletHole", ImpactTextures.EnsureBulletHole(Settings, overwrite), 0.1f, overwrite);
            scorch = DecalPrefab("Decal_Scorch", ImpactTextures.EnsureScorch(Settings, overwrite), 2.5f, overwrite);
            splat = DecalPrefab("Decal_BloodSplat", ImpactTextures.EnsureBloodSplat(Settings, blood, overwrite), 0.6f, overwrite);
            var added = EnsureDecalFeature();
            if (added > 0) Debug.Log($"[Toolkit] Added the Decal renderer feature to {added} URP renderer(s).");
#else
            Debug.LogWarning("[Toolkit] URP isn't installed, so no decals (bullet holes, splats, scorch marks) were created.");
#endif

            var path = LibraryPath;
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            AssetDatabase.Refresh();
            var lib = AssetDatabase.LoadAssetAtPath<ImpactLibrary>(path);
            var isNew = lib == null;
            if (isNew) lib = ScriptableObject.CreateInstance<ImpactLibrary>();

            void Set(ref GameObject field, GameObject value)
            {
                if (value != null && (overwrite || field == null)) field = value;
            }

            Set(ref lib.muzzleFlash, Fx("MuzzleFlashLarge"));
            Set(ref lib.shellEject, Fx("ShellEject"));
            Set(ref lib.barrelSmoke, Fx("BarrelSmoke"));
            Set(ref lib.tracer, Fx("BulletTracer"));
            Set(ref lib.explosion, Fx("Explosion"));
            Set(ref lib.bloodHit, Fx("BloodHit"));
            Set(ref lib.bloodSpray, Fx("BloodSpray"));
            Set(ref lib.bloodSplatDecal, splat);
            Set(ref lib.scorchDecal, scorch);

            if (overwrite || lib.surfaces.Count == 0)
            {
                lib.surfaces = new List<ImpactLibrary.SurfaceImpact>
                {
                    Entry(SurfaceType.Concrete, Fx("Impact_Concrete"), hole, 0.08f, 0.12f),
                    Entry(SurfaceType.Metal, Fx("Impact_Metal"), hole, 0.05f, 0.08f),
                    Entry(SurfaceType.Wood, Fx("Impact_Wood"), hole, 0.07f, 0.1f),
                    Entry(SurfaceType.Dirt, Fx("Impact_Dirt"), hole, 0.1f, 0.15f),
                    Entry(SurfaceType.Water, Fx("Impact_Water"), null, 0f, 0f),
                    Entry(SurfaceType.Glass, Fx("Impact_Glass"), hole, 0.05f, 0.08f),
                    Entry(SurfaceType.Flesh, Fx("BloodHit"), null, 0f, 0f),
                };
            }

            if (isNew) AssetDatabase.CreateAsset(lib, path);
            else EditorUtility.SetDirty(lib);
            AssetDatabase.SaveAssets();

            Debug.Log($"[Toolkit] Impact kit ready: {path}", lib);
            EditorGUIUtility.PingObject(lib);
            return lib;
        }

        static ImpactLibrary.SurfaceImpact Entry(SurfaceType surface, GameObject effect, GameObject decal, float min, float max) => new()
        {
            surface = surface,
            effect = effect,
            decal = decal,
            decalSize = new Vector2(min, max),
        };

#if TOOLKIT_URP
        static GameObject DecalPrefab(string name, Texture2D texture, float size, bool overwrite)
        {
            var prefabPath = $"{DecalPrefabFolder}/{name}.prefab";
            if (!overwrite && File.Exists(prefabPath))
                return AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);

            var shader = Shader.Find(DecalShaderName);
            if (shader == null)
            {
                Debug.LogError($"[Toolkit] Shader '{DecalShaderName}' not found, so decal '{name}' wasn't created.");
                return null;
            }

            Directory.CreateDirectory(DecalMaterialFolder);
            Directory.CreateDirectory(DecalPrefabFolder);
            AssetDatabase.Refresh();

            var matPath = $"{DecalMaterialFolder}/M_{name}.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            var newMat = mat == null;
            if (newMat) mat = new Material(shader) { name = $"M_{name}" };
            mat.SetTexture("Base_Map", texture);
            mat.enableInstancing = true;
            if (newMat) AssetDatabase.CreateAsset(mat, matPath);
            else EditorUtility.SetDirty(mat);

            var go = new GameObject(name);
            var projector = go.AddComponent<DecalProjector>();
            projector.material = mat;
            projector.pivot = Vector3.zero;
            projector.size = new Vector3(size, size, Mathf.Clamp(size * 0.5f, 0.1f, 0.5f));
            projector.drawDistance = 60f;
            projector.fadeScale = 0.9f;

            var prefab = PrefabUtility.SaveAsPrefabAsset(go, prefabPath);
            Object.DestroyImmediate(go);
            return prefab;
        }

        /// <summary>Adds a DecalRendererFeature to every URP renderer in use that doesn't have one. Returns how many were changed.</summary>
        public static int EnsureDecalFeature()
        {
            var assets = new HashSet<UniversalRenderPipelineAsset>();
            if (GraphicsSettings.defaultRenderPipeline is UniversalRenderPipelineAsset main) assets.Add(main);
            for (var i = 0; i < QualitySettings.count; i++)
            {
                if (QualitySettings.GetRenderPipelineAssetAt(i) is UniversalRenderPipelineAsset q) assets.Add(q);
            }

            var listField = typeof(UniversalRenderPipelineAsset).GetField("m_RendererDataList", BindingFlags.Instance | BindingFlags.NonPublic);
            var mapField = typeof(ScriptableRendererData).GetField("m_RendererFeatureMap", BindingFlags.Instance | BindingFlags.NonPublic);
            var changed = 0;
            var done = new HashSet<ScriptableRendererData>();
            foreach (var asset in assets)
            {
                if (listField?.GetValue(asset) is not ScriptableRendererData[] list) continue;
                foreach (var data in list)
                {
                    if (data == null || !done.Add(data)) continue;
                    if (data.rendererFeatures.Any(f => f is DecalRendererFeature)) continue;

                    var feature = ScriptableObject.CreateInstance<DecalRendererFeature>();
                    feature.name = "Decal";
                    AssetDatabase.AddObjectToAsset(feature, data);
                    data.rendererFeatures.Add(feature);
                    if (mapField?.GetValue(data) is List<long> map &&
                        AssetDatabase.TryGetGUIDAndLocalFileIdentifier(feature, out _, out long localId))
                        map.Add(localId);

                    data.SetDirty();
                    EditorUtility.SetDirty(data);
                    changed++;
                }
            }

            if (changed > 0) AssetDatabase.SaveAssets();
            return changed;
        }
#endif
    }
}
