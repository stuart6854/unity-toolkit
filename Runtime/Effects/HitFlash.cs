using System.Collections.Generic;
using UnityEngine;

namespace StuMillman.Toolkit.Effects
{
    /// <summary>
    /// Briefly tints a character's renderers when hit. Uses MaterialPropertyBlocks, so materials aren't changed.
    /// <code>GetComponent&lt;HitFlash&gt;().Flash();</code>
    /// </summary>
    [DisallowMultipleComponent]
    [AddComponentMenu("Toolkit/Effects/Hit Flash")]
    public class HitFlash : MonoBehaviour
    {
        [Tooltip("Flash colour.")]
        public Color color = new(1f, 0.25f, 0.25f);

        [Tooltip("Seconds to fade back to normal.")]
        [Min(0.01f)] public float duration = 0.15f;

        [Tooltip("Also flash emission (only visible on materials with emission enabled).")]
        public bool emission = true;

        [Tooltip("Colour property to tint. URP Lit/Unlit use _BaseColor.")]
        public string colorProperty = "_BaseColor";

        Renderer[] _renderers;
        readonly List<Color[]> _originals = new();
        MaterialPropertyBlock _block;
        Color _current;
        float _age = -1f;
        int _colorId, _emissionId;

        void Awake() => Refresh();

        /// <summary>Re-collects child renderers (call after swapping models or equipment).</summary>
        public void Refresh()
        {
            Restore();
            _block ??= new MaterialPropertyBlock();
            _colorId = Shader.PropertyToID(colorProperty);
            _emissionId = Shader.PropertyToID("_EmissionColor");
            _renderers = GetComponentsInChildren<Renderer>(true);
            _originals.Clear();
            foreach (var r in _renderers)
            {
                var mats = r.sharedMaterials;
                var colors = new Color[mats.Length];
                for (var i = 0; i < mats.Length; i++)
                    colors[i] = mats[i] != null && mats[i].HasProperty(_colorId) ? mats[i].GetColor(_colorId) : Color.white;
                _originals.Add(colors);
            }
        }

        public void Flash() => Flash(color);

        public void Flash(Color flashColor)
        {
            _current = flashColor;
            _age = 0f;
            Apply(1f);
        }

        void Update()
        {
            if (_age < 0f) return;
            _age += Time.deltaTime;
            var k = 1f - Mathf.Clamp01(_age / duration);
            if (k <= 0f)
            {
                Restore();
                _age = -1f;
                return;
            }

            Apply(k);
        }

        void OnDisable() => Restore();

        void Apply(float k)
        {
            for (var r = 0; r < _renderers.Length; r++)
            {
                var renderer = _renderers[r];
                if (renderer == null) continue;
                var colors = _originals[r];
                for (var i = 0; i < colors.Length; i++)
                {
                    _block.Clear();
                    _block.SetColor(_colorId, Color.Lerp(colors[i], _current, k));
                    if (emission) _block.SetColor(_emissionId, _current * (k * 2f));
                    renderer.SetPropertyBlock(_block, i);
                }
            }
        }

        void Restore()
        {
            if (_renderers == null || _block == null) return;
            _block.Clear();
            foreach (var renderer in _renderers)
            {
                if (renderer == null) continue;
                for (var i = 0; i < renderer.sharedMaterials.Length; i++)
                    renderer.SetPropertyBlock(_block, i);
            }
        }
    }
}
