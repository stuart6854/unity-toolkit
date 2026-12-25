using System;
using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEngine;

namespace StuMillman.Toolkit.Editor.Blender
{
    /// <summary>
    /// Finds project materials by Blender material name. Ignores case, Blender's ".001" suffixes and an "M_" prefix
    /// on either side. Create one per import or batch, because it caches the material list.
    /// </summary>
    class BlenderMaterials
    {
        static readonly Regex DuplicateSuffix = new(@"\.\d{3}$");

        readonly Dictionary<string, string> _paths = new(StringComparer.OrdinalIgnoreCase);
        readonly string _fallback;

        public BlenderMaterials(BlenderSyncSettings settings)
        {
            _fallback = settings.fallbackMaterial;
            if (!AssetDatabase.IsValidFolder(settings.materialsFolder)) return;

            foreach (var guid in AssetDatabase.FindAssets("t:Material", new[] { settings.materialsFolder }))
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                // Skips materials embedded in models.
                if (path.EndsWith(".mat", StringComparison.OrdinalIgnoreCase))
                    _paths.TryAdd(Path.GetFileNameWithoutExtension(path), path);
            }
        }

        /// <summary>The matching project material, else the fallback material, else null.</summary>
        public Material Find(string blenderName, out string path)
        {
            path = null;
            if (!string.IsNullOrEmpty(blenderName))
            {
                var name = DuplicateSuffix.Replace(blenderName, "");
                var found = _paths.TryGetValue(blenderName, out path) ||
                            _paths.TryGetValue(name, out path) ||
                            _paths.TryGetValue("M_" + name, out path) ||
                            (name.StartsWith("M_", StringComparison.OrdinalIgnoreCase) && _paths.TryGetValue(name.Substring(2), out path));
                if (found) return AssetDatabase.LoadAssetAtPath<Material>(path);
            }

            return !string.IsNullOrEmpty(_fallback) && _paths.TryGetValue(_fallback, out path)
                ? AssetDatabase.LoadAssetAtPath<Material>(path)
                : null;
        }
    }
}
