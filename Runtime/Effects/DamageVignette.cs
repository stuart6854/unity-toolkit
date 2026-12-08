#if TOOLKIT_URP
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace StuMillman.Toolkit.Effects
{
    /// <summary>
    /// Red screen-edge vignette for taking damage and low health, using its own global URP Volume.
    /// The camera needs Post Processing enabled.
    /// <code>
    /// DamageVignette.Instance.Hit();
    /// DamageVignette.Instance.SetHealth(current / max);
    /// </code>
    /// </summary>
    [AddComponentMenu("Toolkit/Effects/Damage Vignette")]
    public class DamageVignette : MonoBehaviour
    {
        public static DamageVignette Instance { get; private set; }

        public Color color = new(0.55f, 0f, 0f);

        [Header("Hit")]
        [Range(0f, 1f)] public float hitIntensity = 0.45f;
        [Min(0.01f)] public float hitFadeTime = 0.4f;

        [Header("Low health")]
        [Tooltip("Health fraction below which the vignette starts to pulse.")]
        [Range(0f, 1f)] public float lowHealthThreshold = 0.3f;
        [Range(0f, 1f)] public float lowHealthIntensity = 0.4f;
        [Tooltip("Pulses per second at low health.")]
        public float heartbeatRate = 1.2f;

        [Tooltip("Volume priority. Higher than your other volumes so this vignette wins.")]
        public float priority = 100f;

        Volume _volume;
        VolumeProfile _profile;
        Vignette _vignette;
        float _hit;
        float _health = 1f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => Instance = null;

        void OnEnable()
        {
            Instance = this;
            if (_profile == null)
            {
                _profile = ScriptableObject.CreateInstance<VolumeProfile>();
                _profile.hideFlags = HideFlags.DontSave;
                _vignette = _profile.Add<Vignette>(true);
                _vignette.intensity.Override(0f);
                _vignette.smoothness.Override(0.6f);
                _vignette.color.Override(color);
            }

            if (_volume == null)
            {
                _volume = gameObject.AddComponent<Volume>();
                _volume.hideFlags = HideFlags.DontSave | HideFlags.NotEditable;
            }

            _volume.isGlobal = true;
            _volume.priority = priority;
            _volume.sharedProfile = _profile;
            _volume.enabled = true;
        }

        void OnDisable()
        {
            if (Instance == this) Instance = null;
            if (_volume != null) _volume.enabled = false;
        }

        void OnDestroy()
        {
            if (_profile != null) Destroy(_profile);
        }

        /// <summary>Flash the vignette. <paramref name="strength"/> 0-1 scales the hit intensity.</summary>
        public void Hit(float strength = 1f) => _hit = Mathf.Max(_hit, Mathf.Clamp01(strength));

        /// <summary>Current health as a fraction (0-1). Below the threshold the vignette pulses.</summary>
        public void SetHealth(float health01) => _health = Mathf.Clamp01(health01);

        void Update()
        {
            _hit = Mathf.MoveTowards(_hit, 0f, Time.unscaledDeltaTime / hitFadeTime);

            var low = lowHealthThreshold > 0f && _health < lowHealthThreshold ? 1f - _health / lowHealthThreshold : 0f;
            var beat = 0.75f + 0.25f * Mathf.Sin(Time.unscaledTime * heartbeatRate * Mathf.PI * 2f);

            _vignette.color.value = color;
            _vignette.intensity.value = Mathf.Max(_hit * hitIntensity, low * lowHealthIntensity * beat);
        }
    }
}
#endif
