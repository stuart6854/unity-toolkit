using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace StuMillman.Toolkit.Editor.Tools
{
    /// <summary>
    /// When enabled, pressing Play always starts in the first Build Settings scene (Bootstrap),
    /// then loads the scene(s) you were editing.
    /// </summary>
    [InitializeOnLoad]
    public static class BootstrapPlayModeEditor
    {
        const string MenuPath = "Tools/Toolkit/Bootstrap Play Mode";
        const string ScenesKey = BootstrapPlayMode.ScenesKey;
        static string PrefKey => "StuMillman.Toolkit.BootstrapPlayMode.Enabled." + Application.dataPath.GetHashCode();

        public static bool Enabled
        {
            get => EditorPrefs.GetBool(PrefKey, true);
            set
            {
                if (value == Enabled) return;
                EditorPrefs.SetBool(PrefKey, value);
                UpdateStartScene();
            }
        }

        static BootstrapPlayModeEditor()
        {
            EditorApplication.playModeStateChanged += OnPlayModeChanged;
            EditorApplication.delayCall += UpdateStartScene;
        }

        [MenuItem(MenuPath, priority = 20)]
        static void Toggle() => Enabled = !Enabled;

        [MenuItem(MenuPath, true)]
        static bool ToggleValidate()
        {
            Menu.SetChecked(MenuPath, Enabled);
            return !EditorApplication.isPlayingOrWillChangePlaymode;
        }

        static string BootstrapPath => EditorBuildSettings.scenes.FirstOrDefault(s => s.enabled)?.path;

        static void UpdateStartScene()
        {
            var path = BootstrapPath;
            EditorSceneManager.playModeStartScene = Enabled && !string.IsNullOrEmpty(path)
                ? AssetDatabase.LoadAssetAtPath<SceneAsset>(path)
                : null;
        }

        static void OnPlayModeChanged(PlayModeStateChange state)
        {
            switch (state)
            {
                case PlayModeStateChange.ExitingEditMode:
                    UpdateStartScene();
                    RememberEditedScenes();
                    break;

                case PlayModeStateChange.EnteredPlayMode:
                    LoadEditedScenes();
                    break;

                case PlayModeStateChange.EnteredEditMode:
                    SceneManager.sceneLoaded -= OnSceneLoaded;
                    BootstrapPlayMode.Clear();
                    break;
            }
        }

        static void RememberEditedScenes()
        {
            BootstrapPlayMode.Clear();
            if (EditorSceneManager.playModeStartScene == null)
                return;

            var bootstrap = BootstrapPath;
            var active = SceneManager.GetActiveScene().path;

            // Active scene first, then any other loaded scenes. Unsaved scenes and Bootstrap are skipped.
            var paths = Enumerable.Range(0, SceneManager.sceneCount)
                .Select(SceneManager.GetSceneAt)
                .Where(s => s.isLoaded && !string.IsNullOrEmpty(s.path) && s.path != bootstrap)
                .Select(s => s.path)
                .OrderBy(p => p == active ? 0 : 1)
                .ToArray();

            if (paths.Length > 0)
            {
                SessionState.SetString(ScenesKey, string.Join("|", paths));
                SessionState.SetString(BootstrapPlayMode.BootstrapKey, bootstrap);
            }
        }

        static void LoadEditedScenes()
        {
            var saved = SessionState.GetString(ScenesKey, string.Empty);
            if (string.IsNullOrEmpty(saved))
                return;

            // Only load when Play Mode actually started in Bootstrap (not e.g. a play-mode test's scene).
            if (SceneManager.GetActiveScene().path != SessionState.GetString(BootstrapPlayMode.BootstrapKey, string.Empty))
            {
                BootstrapPlayMode.Clear();
                return;
            }

            var paths = saved.Split('|');
            _firstEditedScene = paths[0];
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;

            for (var i = 0; i < paths.Length; i++)
            {
                var mode = i == 0 ? LoadSceneMode.Single : LoadSceneMode.Additive;
                EditorSceneManager.LoadSceneInPlayMode(paths[i], new LoadSceneParameters(mode));
            }
        }

        static string _firstEditedScene;

        // Bootstrap's Awake/Start have run by now, so the flag is no longer needed for this session.
        static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (scene.path != _firstEditedScene) return;
            SceneManager.sceneLoaded -= OnSceneLoaded;
            BootstrapPlayMode.Clear();
        }
    }
}
