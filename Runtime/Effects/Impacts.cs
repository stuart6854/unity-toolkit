using System;
using System.Collections.Generic;
using UnityEngine;
#if TOOLKIT_URP
using UnityEngine.Rendering.Universal;
#endif
using Random = UnityEngine.Random;

namespace StuMillman.Toolkit.Effects
{
    /// <summary>
    /// One-line combat effects using an <see cref="ImpactLibrary"/>. Everything is pooled.
    /// <code>
    /// if (Physics.Raycast(muzzle.position, muzzle.forward, out var hit, 100f))
    /// {
    ///     Impacts.Hit(hit);                          // effect + bullet hole + sound for the surface
    ///     Impacts.Tracer(muzzle.position, hit.point);
    /// }
    /// Impacts.MuzzleFlash(muzzle);
    /// Impacts.EjectShell(ejectionPort);
    /// </code>
    /// </summary>
    public static class Impacts
    {
        static ImpactLibrary _library;
        static bool _warned;
        static readonly Queue<(PooledEffect effect, int serial)> Decals = new();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            _library = null;
            _warned = false;
            Decals.Clear();
        }

        /// <summary>The library in use. Loaded from Resources/ImpactLibrary unless you assign one.</summary>
        public static ImpactLibrary Library
        {
            get
            {
                if (_library == null) _library = Resources.Load<ImpactLibrary>(ImpactLibrary.ResourcesPath);
                if (_library == null && !_warned)
                {
                    _warned = true;
                    Debug.LogWarning("[Toolkit] No ImpactLibrary found. Create one with Tools > Toolkit > VFX Library > Create Impact Kit, or assign Impacts.Library.");
                }

                return _library;
            }
            set => _library = value;
        }

        /// <summary>
        /// Surface type of a collider: a <see cref="Surface"/> component on it or a parent, else a
        /// <see cref="SurfaceType"/> name in its Physics Material's name, else Default.
        /// </summary>
        public static SurfaceType GetSurface(Collider collider)
        {
            if (collider == null) return SurfaceType.Default;

            var surface = collider.GetComponentInParent<Surface>();
            if (surface != null) return surface.type;

            var material = collider.sharedMaterial;
            if (material != null)
            {
                foreach (SurfaceType type in Enum.GetValues(typeof(SurfaceType)))
                {
                    if (type != SurfaceType.Default && material.name.IndexOf(type.ToString(), StringComparison.OrdinalIgnoreCase) >= 0)
                        return type;
                }
            }

            return SurfaceType.Default;
        }

        /// <summary>Bullet impact for a raycast hit: effect, decal (attached to what was hit) and sound.</summary>
        public static void Hit(RaycastHit hit, bool decal = true) =>
            Hit(hit.point, hit.normal, GetSurface(hit.collider), hit.collider != null ? hit.collider.transform : null, decal);

        /// <summary>Bullet impact on a given surface. <paramref name="attachTo"/> carries the decal if it moves.</summary>
        public static void Hit(Vector3 point, Vector3 normal, SurfaceType surface, Transform attachTo = null, bool decal = true)
        {
            var lib = Library;
            if (lib == null) return;

            if (surface == SurfaceType.Flesh)
            {
                Blood(point, -normal, splat: decal);
                PlaySound(lib.Get(surface), point);
                return;
            }

            var entry = lib.Get(surface);
            if (entry == null) return;

            VfxPool.Spawn(entry.effect, point + normal * 0.01f, Quaternion.LookRotation(normal));
            if (decal && entry.decal != null)
                Decal(entry.decal, point, normal, Random.Range(entry.decalSize.x, entry.decalSize.y), attachTo);
            PlaySound(entry, point);
        }

        /// <summary>
        /// Blood hit at <paramref name="point"/> spraying along <paramref name="direction"/> (the bullet's direction).
        /// Splats onto a wall behind within the library's splat distance, else onto the floor below.
        /// </summary>
        public static void Blood(Vector3 point, Vector3 direction, bool splat = true, bool heavy = false)
        {
            var lib = Library;
            if (lib == null) return;
            if (direction.sqrMagnitude < 1e-6f) direction = Vector3.down;
            direction.Normalize();

            VfxPool.Spawn(heavy && lib.bloodSpray != null ? lib.bloodSpray : lib.bloodHit, point, Quaternion.LookRotation(direction));
            if (!splat || lib.bloodSplatDecal == null) return;

            // Start a little ahead so the ray doesn't hit the character that was shot.
            var start = point + direction * 0.3f;
            if (Physics.Raycast(start, direction, out var hit, lib.bloodSplatDistance, ~0, QueryTriggerInteraction.Ignore) ||
                Physics.Raycast(start, Vector3.down, out hit, 3f, ~0, QueryTriggerInteraction.Ignore))
            {
                Decal(lib.bloodSplatDecal, hit.point, hit.normal, Random.Range(lib.bloodSplatSize.x, lib.bloodSplatSize.y), hit.collider.transform);
            }
        }

        /// <summary>Muzzle flash attached to the muzzle (its +Z is the firing direction).</summary>
        public static GameObject MuzzleFlash(Transform muzzle, bool smoke = true)
        {
            var lib = Library;
            if (lib == null || muzzle == null) return null;
            if (smoke) VfxPool.Spawn(lib.barrelSmoke, muzzle.position, muzzle.rotation);
            return VfxPool.Spawn(lib.muzzleFlash, muzzle.position, muzzle.rotation, muzzle);
        }

        /// <summary>Ejects a shell casing towards the port's +X (right), in world space.</summary>
        public static GameObject EjectShell(Transform ejectionPort)
        {
            var lib = Library;
            if (lib == null || ejectionPort == null) return null;
            return VfxPool.Spawn(lib.shellEject, ejectionPort.position, ejectionPort.rotation);
        }

        /// <summary>Bullet tracer travelling from <paramref name="from"/> to <paramref name="to"/>.</summary>
        public static GameObject Tracer(Vector3 from, Vector3 to)
        {
            var lib = Library;
            if (lib == null || lib.tracer == null) return null;

            var delta = to - from;
            var distance = delta.magnitude;
            if (distance < 0.5f) return null;

            var go = VfxPool.Spawn(lib.tracer, from, Quaternion.LookRotation(delta));
            var ps = go.GetComponent<ParticleSystem>();
            if (ps != null)
            {
                ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                var main = ps.main;
                main.startSpeed = lib.tracerSpeed;
                main.startLifetime = distance / Mathf.Max(1f, lib.tracerSpeed);
                ps.Play(true);
            }

            return go;
        }

        /// <summary>Explosion at a point, with a scorch mark on the ground below.</summary>
        public static GameObject Explosion(Vector3 point, bool scorch = true)
        {
            var lib = Library;
            if (lib == null) return null;

            var go = VfxPool.Spawn(lib.explosion, point, Quaternion.identity);
            if (scorch && lib.scorchDecal != null &&
                Physics.Raycast(point + Vector3.up * 0.5f, Vector3.down, out var hit, 3f, ~0, QueryTriggerInteraction.Ignore))
            {
                Decal(lib.scorchDecal, hit.point, hit.normal, Random.Range(lib.scorchSize.x, lib.scorchSize.y), hit.collider.transform);
            }

            return go;
        }

        /// <summary>
        /// Places a decal prefab on a surface with a random rotation. It fades out after the library's decal lifetime,
        /// and the oldest decals are removed beyond the library's max count.
        /// </summary>
        public static GameObject Decal(GameObject prefab, Vector3 point, Vector3 normal, float size, Transform attachTo = null)
        {
            if (prefab == null) return null;
            var lib = Library;
            var lifetime = lib != null ? lib.decalLifetime : 30f;
            var fade = lib != null ? lib.decalFadeTime : 2f;
            var max = lib != null ? lib.maxDecals : 100;

            var rotation = Quaternion.LookRotation(-normal) * Quaternion.Euler(0f, 0f, Random.Range(0f, 360f));
            var go = VfxPool.Spawn(prefab, point, rotation, attachTo, lifetime, fade);

#if TOOLKIT_URP
            var projector = go.GetComponent<DecalProjector>();
            if (projector != null)
            {
                projector.pivot = Vector3.zero; // centred on the surface, projecting into it
                projector.size = new Vector3(size, size, projector.size.z);
            }
#endif

            var fx = go.GetComponent<PooledEffect>();
            Decals.Enqueue((fx, fx.Serial));
            while (Decals.Count > max)
            {
                var (old, serial) = Decals.Dequeue();
                if (old != null && old.Serial == serial && old.gameObject.activeSelf)
                    VfxPool.Release(old.gameObject);
            }

            return go;
        }

        static void PlaySound(ImpactLibrary.SurfaceImpact entry, Vector3 point)
        {
            if (entry == null || entry.sounds == null || entry.sounds.Length == 0) return;
            var clip = entry.sounds[Random.Range(0, entry.sounds.Length)];
            if (clip != null) AudioSource.PlayClipAtPoint(clip, point, entry.volume);
        }
    }
}
