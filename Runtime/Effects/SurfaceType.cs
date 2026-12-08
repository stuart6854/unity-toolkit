using UnityEngine;

namespace StuMillman.Toolkit.Effects
{
    /// <summary>Surface material used to pick impact effects, decals and sounds.</summary>
    public enum SurfaceType
    {
        /// <summary>Unknown surface. Uses the library's fallback.</summary>
        Default = 0,
        Concrete = 1,
        Metal = 2,
        Wood = 3,
        Dirt = 4,
        Water = 5,
        Glass = 6,
        /// <summary>Characters and creatures. Spawns blood.</summary>
        Flesh = 7,
    }

    /// <summary>
    /// Marks a collider (or everything under this object) as a surface type for <see cref="Impacts"/>.
    /// Without this, the collider's Physics Material name is checked (e.g. "Metal", "PM_Wood").
    /// </summary>
    [AddComponentMenu("Toolkit/Effects/Surface")]
    public class Surface : MonoBehaviour
    {
        [Tooltip("Surface type for bullet impacts, decals and sounds.")]
        public SurfaceType type = SurfaceType.Concrete;
    }
}
