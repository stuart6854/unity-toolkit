using UnityEditor;
using UnityEngine;

namespace StuMillman.Toolkit.Editor.Greybox
{
    /// <summary>Per-user greybox settings (EditorPrefs). Also shown in Preferences > Toolkit and the Greybox overlay.</summary>
    public static class GreyboxSettings
    {
        const string Prefix = "StuMillman.Toolkit.Greybox.";

        /// <summary>Snap sizes (resize handles) and spawn positions to <see cref="SnapSize"/>.</summary>
        public static bool SnapEnabled
        {
            get => EditorPrefs.GetBool(Prefix + "Snap", true);
            set => EditorPrefs.SetBool(Prefix + "Snap", value);
        }

        /// <summary>Snap increment in metres.</summary>
        public static float SnapSize
        {
            get => Mathf.Max(0.01f, EditorPrefs.GetFloat(Prefix + "SnapSize", 0.25f));
            set => EditorPrefs.SetFloat(Prefix + "SnapSize", Mathf.Max(0.01f, value));
        }

        /// <summary>Show face handles for resizing the selected shape in the Scene view.</summary>
        public static bool HandlesEnabled
        {
            get => EditorPrefs.GetBool(Prefix + "Handles", true);
            set => EditorPrefs.SetBool(Prefix + "Handles", value);
        }

        public static float SnapLength(float value)
        {
            if (!SnapEnabled) return value;
            var step = SnapSize;
            return Mathf.Max(step, Mathf.Round(value / step) * step);
        }

        public static Vector3 SnapSizeVector(Vector3 size) => new(SnapLength(size.x), SnapLength(size.y), SnapLength(size.z));

        /// <summary>Snaps X and Z (Y is left alone so shapes sit on what they were placed on).</summary>
        public static Vector3 SnapPoint(Vector3 p)
        {
            if (!SnapEnabled) return p;
            var step = SnapSize;
            return new Vector3(Mathf.Round(p.x / step) * step, p.y, Mathf.Round(p.z / step) * step);
        }
    }
}
