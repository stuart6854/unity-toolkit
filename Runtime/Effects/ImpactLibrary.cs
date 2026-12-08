using System;
using System.Collections.Generic;
using UnityEngine;

namespace StuMillman.Toolkit.Effects
{
    /// <summary>
    /// Effects, decals and sounds used by <see cref="Impacts"/>. Tools > Toolkit > VFX Library > Create Impact Kit
    /// generates one at Resources/ImpactLibrary, which <see cref="Impacts"/> loads automatically.
    /// </summary>
    [CreateAssetMenu(menuName = "Toolkit/Impact Library", fileName = "ImpactLibrary")]
    public class ImpactLibrary : ScriptableObject
    {
        /// <summary>Resources path <see cref="Impacts"/> loads from when no library is assigned.</summary>
        public const string ResourcesPath = "ImpactLibrary";

        [Serializable]
        public class SurfaceImpact
        {
            public SurfaceType surface;

            [Tooltip("Effect spawned at the hit point, facing out along the surface normal (+Z).")]
            public GameObject effect;

            [Tooltip("Decal left on the surface (e.g. a bullet hole). Optional.")]
            public GameObject decal;

            [Tooltip("Random decal size range in metres.")]
            public Vector2 decalSize = new(0.08f, 0.12f);

            [Tooltip("Random impact sound. Optional.")]
            public AudioClip[] sounds = Array.Empty<AudioClip>();

            [Range(0f, 1f)] public float volume = 0.7f;
        }

        [Tooltip("Per-surface impacts.")]
        public List<SurfaceImpact> surfaces = new();

        [Tooltip("Used for Default surfaces and any surface without an entry.")]
        public SurfaceType fallback = SurfaceType.Concrete;

        [Header("Blood")]
        public GameObject bloodHit;
        public GameObject bloodSpray;
        public GameObject bloodSplatDecal;
        public Vector2 bloodSplatSize = new(0.4f, 0.9f);

        [Tooltip("How far behind a hit blood can splat onto walls or the floor.")]
        public float bloodSplatDistance = 3f;

        [Header("Weapons")]
        public GameObject muzzleFlash;
        public GameObject shellEject;
        public GameObject barrelSmoke;
        public GameObject tracer;

        [Tooltip("Tracer speed in m/s.")]
        public float tracerSpeed = 150f;

        [Header("Explosions")]
        public GameObject explosion;
        public GameObject scorchDecal;
        public Vector2 scorchSize = new(2f, 3f);

        [Header("Decals")]
        [Tooltip("Oldest decals are removed beyond this count.")]
        [Min(1)] public int maxDecals = 100;

        [Tooltip("Seconds before a decal fades out.")]
        [Min(0.1f)] public float decalLifetime = 30f;

        [Tooltip("Seconds the fade-out takes (at the end of the lifetime).")]
        [Min(0f)] public float decalFadeTime = 2f;

        /// <summary>The entry for a surface, or the fallback entry.</summary>
        public SurfaceImpact Get(SurfaceType surface)
        {
            SurfaceImpact fallbackEntry = null;
            foreach (var entry in surfaces)
            {
                if (entry.surface == surface) return entry;
                if (entry.surface == fallback) fallbackEntry = entry;
            }

            return fallbackEntry;
        }
    }
}
