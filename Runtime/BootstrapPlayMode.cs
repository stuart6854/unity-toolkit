namespace StuMillman.Toolkit
{
    /// <summary>
    /// Info about the editor's Bootstrap Play Mode (Tools > Toolkit > Bootstrap Play Mode).
    /// </summary>
    public static class BootstrapPlayMode
    {
        internal const string ScenesKey = "StuMillman.Toolkit.BootstrapPlayMode.Scenes";
        internal const string BootstrapKey = "StuMillman.Toolkit.BootstrapPlayMode.Bootstrap";

        /// <summary>
        /// True when Play was pressed in another scene and the editor is about to load that scene after Bootstrap.
        /// Bootstrap code should skip loading its own first scene (e.g. MainMenu) when this is true.
        /// It becomes false once the edited scene has loaded, and is never true when Play Mode didn't start in
        /// Bootstrap (e.g. play-mode tests that load Bootstrap themselves). Always false in builds.
        /// </summary>
        public static bool WillLoadEditedScene
        {
            get
            {
#if UNITY_EDITOR
                return !string.IsNullOrEmpty(UnityEditor.SessionState.GetString(ScenesKey, string.Empty));
#else
                return false;
#endif
            }
        }

#if UNITY_EDITOR
        /// <summary>Forgets the pending edited-scene load.</summary>
        internal static void Clear()
        {
            UnityEditor.SessionState.EraseString(ScenesKey);
            UnityEditor.SessionState.EraseString(BootstrapKey);
        }

        // Runs after the first scene's Awake/OnEnable and before Start. If Play Mode didn't start in Bootstrap
        // (the Test Runner's scene, or the start scene override wasn't applied), nothing will be loaded.
        [UnityEngine.RuntimeInitializeOnLoadMethod(UnityEngine.RuntimeInitializeLoadType.AfterSceneLoad)]
        static void VerifyStartScene()
        {
            if (!WillLoadEditedScene) return;
            var bootstrap = UnityEditor.SessionState.GetString(BootstrapKey, string.Empty);
            if (UnityEngine.SceneManagement.SceneManager.GetActiveScene().path != bootstrap)
                Clear();
        }
#endif
    }
}
