using UnityEngine;

namespace StuMillman.Toolkit.Effects
{
    /// <summary>Flashes a light when enabled, then fades it out (e.g. muzzle flashes, explosions).</summary>
    [RequireComponent(typeof(Light))]
    [AddComponentMenu("Toolkit/Effects/Light Flash")]
    public class LightFlash : MonoBehaviour
    {
        [Tooltip("Seconds to fade from full intensity to off.")]
        [Min(0.01f)] public float duration = 0.06f;

        Light _light;
        float _peak;
        float _age;

        void Awake()
        {
            _light = GetComponent<Light>();
            _peak = _light.intensity;
        }

        void OnEnable()
        {
            _age = 0f;
            _light.intensity = _peak;
            _light.enabled = true;
        }

        void Update()
        {
            _age += Time.deltaTime;
            var k = 1f - _age / duration;
            if (k <= 0f)
            {
                _light.enabled = false;
                return;
            }

            _light.intensity = _peak * k * k;
        }
    }
}
