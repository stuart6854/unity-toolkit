using System.Collections.Generic;
using UnityEngine;
#if TOOLKIT_URP
using UnityEngine.Rendering.Universal;
#endif

namespace StuMillman.Toolkit.Effects
{
    /// <summary>
    /// Pools effect prefabs. Particle effects return to the pool when all their particles have died;
    /// effects given a lifetime (e.g. decals) return after it, fading decals out first.
    /// </summary>
    public static class VfxPool
    {
        static readonly Dictionary<GameObject, Stack<PooledEffect>> Free = new();
        static Transform _root;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            Free.Clear();
            _root = null;
        }

        static Transform Root
        {
            get
            {
                if (_root != null) return _root;
                var go = new GameObject("[VFX Pool]");
                Object.DontDestroyOnLoad(go);
                _root = go.transform;
                return _root;
            }
        }

        /// <summary>
        /// Spawns (or reuses) an instance of <paramref name="prefab"/>.
        /// </summary>
        /// <param name="parent">Optional object to attach to (e.g. the object that was hit).</param>
        /// <param name="lifetime">Seconds before returning to the pool. 0 = when its particles finish.</param>
        /// <param name="fadeTime">Decals: seconds to fade out at the end of <paramref name="lifetime"/>.</param>
        public static GameObject Spawn(GameObject prefab, Vector3 position, Quaternion rotation, Transform parent = null,
            float lifetime = 0f, float fadeTime = 0f)
        {
            if (prefab == null) return null;

            PooledEffect fx = null;
            if (Free.TryGetValue(prefab, out var stack))
            {
                while (stack.Count > 0 && fx == null)
                    fx = stack.Pop(); // skips instances destroyed with an object they were attached to
            }

            if (fx == null)
            {
                var go = Object.Instantiate(prefab, position, rotation, parent != null ? parent : Root);
                fx = go.GetComponent<PooledEffect>();
                if (fx == null) fx = go.AddComponent<PooledEffect>();
                fx.Prefab = prefab;
            }
            else
            {
                fx.transform.SetParent(parent != null ? parent : Root, false);
                fx.transform.SetPositionAndRotation(position, rotation);
                fx.gameObject.SetActive(true);
            }

            fx.Begin(lifetime, fadeTime);
            return fx.gameObject;
        }

        /// <summary>Returns an instance to the pool (or destroys it if it wasn't spawned by the pool).</summary>
        public static void Release(GameObject instance)
        {
            if (instance == null) return;
            var fx = instance.GetComponent<PooledEffect>();
            if (fx == null || fx.Prefab == null)
            {
                Object.Destroy(instance);
                return;
            }

            fx.gameObject.SetActive(false);
            fx.transform.SetParent(Root, false);
            if (!Free.TryGetValue(fx.Prefab, out var stack))
                Free[fx.Prefab] = stack = new Stack<PooledEffect>();
            stack.Push(fx);
        }
    }

    /// <summary>Added by <see cref="VfxPool"/>. Tracks when an instance is finished.</summary>
    [DisallowMultipleComponent]
    [AddComponentMenu("")]
    public class PooledEffect : MonoBehaviour
    {
        internal GameObject Prefab;

        /// <summary>Increments each time the instance is reused.</summary>
        public int Serial { get; private set; }

        ParticleSystem _particles;
        float _lifetime, _fadeTime, _age;
#if TOOLKIT_URP
        DecalProjector _decal;
        float _decalFade = 1f;
#endif

        void Awake()
        {
            _particles = GetComponent<ParticleSystem>();
#if TOOLKIT_URP
            _decal = GetComponent<DecalProjector>();
            if (_decal != null) _decalFade = _decal.fadeFactor;
#endif
        }

        internal void Begin(float lifetime, float fadeTime)
        {
            Serial++;
            _lifetime = lifetime;
            _fadeTime = Mathf.Min(fadeTime, lifetime);
            _age = 0f;
            if (_particles != null)
            {
                _particles.Clear(true);
                _particles.Play(true);
            }
#if TOOLKIT_URP
            if (_decal != null) _decal.fadeFactor = _decalFade;
#endif
        }

        void Update()
        {
            _age += Time.deltaTime;

            if (_lifetime > 0f)
            {
#if TOOLKIT_URP
                if (_decal != null && _fadeTime > 0f)
                    _decal.fadeFactor = _decalFade * Mathf.Clamp01((_lifetime - _age) / _fadeTime);
#endif
                if (_age >= _lifetime) VfxPool.Release(gameObject);
                return;
            }

            if (_particles != null && _age > 0.1f && !_particles.IsAlive(true))
                VfxPool.Release(gameObject);
        }
    }
}
