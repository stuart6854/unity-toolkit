using System.IO;
using UnityEditor;
using UnityEngine;

namespace StuMillman.Toolkit.Editor.Blender
{
    /// <summary>Project Settings > Toolkit > Blender Sync.</summary>
    static class BlenderSyncSettingsProvider
    {
        const string SettingsPath = "Project/Toolkit/Blender Sync";
        static SerializedObject _so;

        [InitializeOnLoadMethod]
        static void RegisterRules() => EditorApplication.delayCall += () => BlenderSyncSettings.instance.RegisterRules();

        [MenuItem("Tools/Toolkit/Blender Sync", priority = 41)]
        static void Open() => SettingsService.OpenProjectSettings(SettingsPath);

        [SettingsProvider]
        static SettingsProvider Create() => new(SettingsPath, SettingsScope.Project)
        {
            label = "Blender Sync",
            keywords = new[] { "blender", "fbx", "live link", "collider", "lod" },
            activateHandler = (_, _) =>
            {
                BlenderSyncSettings.instance.hideFlags &= ~HideFlags.NotEditable;
                _so = new SerializedObject(BlenderSyncSettings.instance);
            },
            guiHandler = _ => DrawGUI(),
        };

        static void DrawGUI()
        {
            var settings = BlenderSyncSettings.instance;
            _so.Update();
            EditorGUIUtility.labelWidth = 200f;

            EditorGUILayout.LabelField("Blender add-on", EditorStyles.boldLabel);
            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("Install Add-on")) BlenderAddon.Install();
                if (GUILayout.Button("Show Add-on File")) EditorUtility.RevealInFinder(BlenderAddon.SourcePath);
            }

            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Export", EditorStyles.boldLabel);
            Prop("sourceFolder");
            Prop("modelsFolder");

            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Import rules", EditorStyles.boldLabel);
            Prop("colliders");
            Prop("lods");
            using (new EditorGUI.DisabledScope(!settings.lods))
            using (new EditorGUI.IndentLevelScope())
            {
                Prop("lodHeights");
                Prop("cullHeight");
            }
            Prop("remapMaterials");
            using (new EditorGUI.DisabledScope(!settings.remapMaterials))
            using (new EditorGUI.IndentLevelScope())
            {
                Prop("materialsFolder");
                Prop("fallbackMaterial");
            }

            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Live link", EditorStyles.boldLabel);
            BlenderLiveLink.Enabled = EditorGUILayout.Toggle("Enabled (this computer)", BlenderLiveLink.Enabled);
            Prop("port");
            EditorGUILayout.LabelField("Status", BlenderLiveLink.Status);

            EditorGUILayout.Space();
            _so.ApplyModifiedPropertiesWithoutUndo();
            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("Apply")) Apply(settings);
                using (new EditorGUI.DisabledScope(!AssetDatabase.IsValidFolder(settings.modelsFolder)))
                    if (GUILayout.Button("Reimport Synced Models"))
                        AssetDatabase.ImportAsset(settings.modelsFolder, ImportAssetOptions.ImportRecursive | ImportAssetOptions.ForceUpdate);
            }
            EditorGUILayout.HelpBox("Changes take effect when you click Apply.", MessageType.None);
        }

        static void Apply(BlenderSyncSettings settings)
        {
            settings.SaveSettings();
            Directory.CreateDirectory(settings.sourceFolder);
            BlenderLiveLink.Restart();
            AssetDatabase.Refresh(); // Reimports synced models if a rule changed.
        }

        static void Prop(string name) => EditorGUILayout.PropertyField(_so.FindProperty(name), true);
    }
}
