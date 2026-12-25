using System;
using System.IO;
using StuMillman.Toolkit.Editor.ProjectSetup;
using UnityEditor;
using UnityEngine;

namespace StuMillman.Toolkit.Editor.Blender
{
    /// <summary>
    /// Per-project Blender sync settings, saved to ProjectSettings/. A small JSON copy is written next to them
    /// for the Blender add-on, which can't read Unity assets.
    /// </summary>
    [FilePath("ProjectSettings/StuMillmanToolkit/BlenderSyncSettings.asset", FilePathAttribute.Location.ProjectFolder)]
    public class BlenderSyncSettings : ScriptableSingleton<BlenderSyncSettings>
    {
        public const string JsonPath = "ProjectSettings/StuMillmanToolkit/BlenderSync.json";
        internal const string RulesDependency = "StuMillman.Toolkit/BlenderSyncRules";

        [Tooltip("Where Blender exports FBX files. The import rules below apply to FBX files in this folder only.")]
        public string modelsFolder;

        [Tooltip("Folder in the project root (not in Assets) for .blend files. Its subfolders are mirrored in the models folder.")]
        public string sourceFolder = "Blender";

        [Tooltip("Local port used by the live link.")]
        public int port = 9400;

        [Tooltip("Turn UCX_ (convex), UBX_ (box), USP_ (sphere), UCP_ (capsule) and UMC_ (concave mesh) objects into colliders.")]
        public bool colliders = true;

        [Tooltip("Set the screen heights of LOD groups made from _LOD0, _LOD1... objects.")]
        public bool lods = true;

        [Tooltip("Screen height (0-1) at which each LOD switches to the next one. Missing values halve the previous one.")]
        public float[] lodHeights = { 0.5f, 0.25f, 0.12f };

        [Tooltip("Screen height (0-1) below which the last LOD is culled.")]
        [Range(0f, 0.2f)] public float cullHeight = 0.01f;

        [Tooltip("Use project materials with the same name as the Blender materials (an M_ prefix is optional).")]
        public bool remapMaterials = true;

        [Tooltip("Folder searched for matching materials.")]
        public string materialsFolder = "Assets";

        [Tooltip("Name of the project material to use when nothing matches. Empty = keep the imported material.")]
        public string fallbackMaterial = "";

        [Serializable]
        class Json
        {
            public string modelsFolder;
            public string sourceFolder;
            public int port;
        }

        void OnEnable()
        {
            if (string.IsNullOrWhiteSpace(modelsFolder))
                modelsFolder = $"Assets/{ProjectSetupSettings.instance.rootFolder}/Art/Models/Blender";
        }

        /// <summary>True for FBX files the import rules apply to.</summary>
        public bool IsSynced(string assetPath) =>
            assetPath.EndsWith(".fbx", StringComparison.OrdinalIgnoreCase) &&
            assetPath.StartsWith(Clean(modelsFolder) + "/", StringComparison.OrdinalIgnoreCase);

        public void SaveSettings()
        {
            modelsFolder = Clean(modelsFolder);
            sourceFolder = Clean(sourceFolder);
            materialsFolder = Clean(materialsFolder);
            port = Mathf.Clamp(port, 1024, 65535);
            Save(true);
            WriteJson();
            RegisterRules();
        }

        internal void WriteJson()
        {
            var json = JsonUtility.ToJson(new Json { modelsFolder = modelsFolder, sourceFolder = sourceFolder, port = port }, true);
            if (File.Exists(JsonPath) && File.ReadAllText(JsonPath) == json) return;
            Directory.CreateDirectory(Path.GetDirectoryName(JsonPath));
            File.WriteAllText(JsonPath, json);
        }

        /// <summary>Lets Unity reimport synced models when a rule changes (on the next refresh).</summary>
        internal void RegisterRules()
        {
            var rules = $"{colliders}|{lods}|{string.Join(",", lodHeights ?? Array.Empty<float>())}|{cullHeight}|{remapMaterials}|{materialsFolder}|{fallbackMaterial}";
            AssetDatabase.RegisterCustomDependency(RulesDependency, Hash128.Compute(rules));
        }

        static string Clean(string path) => (path ?? "").Replace('\\', '/').Trim().Trim('/');
    }
}
