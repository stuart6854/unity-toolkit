using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using PackageInfo = UnityEditor.PackageManager.PackageInfo;

namespace StuMillman.Toolkit.Editor.Blender
{
    /// <summary>Copies the Blender add-on that ships with this package into the user's Blender versions (4.2+).</summary>
    public static class BlenderAddon
    {
        const string FileName = "toolkit_unity_sync.py";
        static readonly Version Minimum = new(4, 2);

        /// <summary>The add-on file inside this package.</summary>
        public static string SourcePath =>
            Path.Combine(PackageInfo.FindForAssembly(typeof(BlenderAddon).Assembly).resolvedPath, "Tools~", "Blender", FileName);

        public static void Install()
        {
            BlenderSyncSettings.instance.WriteJson();

            var installed = new List<string>();
            foreach (var folder in VersionFolders())
            {
                var addons = Path.Combine(folder, "scripts", "addons");
                Directory.CreateDirectory(addons);
                File.Copy(SourcePath, Path.Combine(addons, FileName), true);
                installed.Add(Path.GetFileName(folder));
            }

            if (installed.Count == 0)
            {
                EditorUtility.DisplayDialog("Blender Sync",
                    $"No Blender {Minimum} or newer settings folder found.\n\n" +
                    "In Blender, use Edit > Preferences > Add-ons > Install from Disk and pick the file shown next.", "Show File");
                EditorUtility.RevealInFinder(SourcePath);
                return;
            }

            Debug.Log($"[Toolkit] Installed the Blender add-on for Blender {string.Join(", ", installed)}.");
            EditorUtility.DisplayDialog("Blender Sync",
                $"Installed for Blender {string.Join(", ", installed)}.\n\n" +
                "Restart Blender, then tick \"Toolkit Unity Sync\" in Edit > Preferences > Add-ons.", "OK");
        }

        static IEnumerable<string> VersionFolders()
        {
            var home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            var root = Application.platform switch
            {
                RuntimePlatform.WindowsEditor => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Blender Foundation", "Blender"),
                RuntimePlatform.OSXEditor => Path.Combine(home, "Library", "Application Support", "Blender"),
                _ => Path.Combine(home, ".config", "blender"),
            };
            if (!Directory.Exists(root)) yield break;

            foreach (var folder in Directory.GetDirectories(root))
                if (Version.TryParse(Path.GetFileName(folder), out var version) && version >= Minimum)
                    yield return folder;
        }
    }
}
