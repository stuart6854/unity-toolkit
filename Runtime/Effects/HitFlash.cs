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

        /// <summary>Pre-flash state of one material slot.</summary>
        sealed class Slot
        {
            public readonly MaterialPropertyBlock Original = new();
            public Color BaseFrom;
            public Color EmissionFrom;
        }

        Renderer[] _renderers;
        Slot[][] _slots;
        MaterialPropertyBlock _work;
        Color _current;
        float _age = -1f;
        int _colorId, _emissionId;

        /// <summary>True while a flash is fading.</summary>
        public bool IsFlashing => _age >= 0f;

        void Awake() => Refresh();

        /// <summary>Re-collects child renderers (call after swapping models or equipment).</summary>
        public void Refresh()
        {
            Restore();
            _work ??= new MaterialPropertyBlock();
            _colorId = Shader.PropertyToID(colorProperty);
            _emissionId = Shader.PropertyToID("_EmissionColor");
            _renderers = GetComponentsInChildren<Renderer>(true);
            _slots = null;
        }

        public void Flash() => Flash(color);

        /// <summary>
        /// Starts (or restarts) the flash. A hit during an active flash extends it; the state saved before the
        /// first hit is what gets restored.
        /// </summary>
        public void Flash(Color flashColor)
        {
            if (_renderers == null) Refresh();
            if (!IsFlashing) Capture();
            _current = flashColor;
            _age = 0f;
            Apply(1f);
        }

        void Update()
        {
            if (!IsFlashing) return;
            _age += Time.deltaTime;
            var k = 1f - Mathf.Clamp01(_age / duration);
            if (k <= 0f)
            {
                Restore();
                return;
            }

            Apply(k);
        }

        void OnDisable() => Restore();

        /// <summary>Saves each slot's current property block and the colours to fade back to.</summary>
        void Capture()
        {
            _slots = new Slot[_renderers.Length][];
            for (var r = 0; r < _renderers.Length; r++)
            {
                var renderer = _renderers[r];
                if (renderer == null) continue;

                var mats = renderer.sharedMaterials;
                var slots = new Slot[mats.Length];
                for (var i = 0; i < mats.Length; i++)
                {
                    var slot = new Slot();
                    renderer.GetPropertyBlock(slot.Original, i);
                    var mat = mats[i];

                    slot.BaseFrom = slot.Original.HasColor(_colorId) ? slot.Original.GetColor(_colorId)
                        : mat != null && mat.HasProperty(_colorId) ? mat.GetColor(_colorId)
                        : Color.white;

                    slot.EmissionFrom = slot.Original.HasColor(_emissionId) ? slot.Original.GetColor(_emissionId)
                        : mat != null && mat.HasProperty(_emissionId) && mat.IsKeywordEnabled("_EMISSION") ? mat.GetColor(_emissionId)
                        : Color.black;

                    slots[i] = slot;
                }

                _slots[r] = slots;
            }
        }

        /// <summary>Writes the flash colours on top of each slot's current block, keeping its other overrides.</summary>
        void Apply(float k)
        {
            if (_slots == null) return;
            for (var r = 0; r < _renderers.Length; r++)
            {
                var renderer = _renderers[r];
                var slots = _slots[r];
                if (renderer == null || slots == null) continue;

                var count = Mathf.Min(slots.Length, renderer.sharedMaterials.Length);
                for (var i = 0; i < count; i++)
                {
                    renderer.GetPropertyBlock(_work, i);
                    _work.SetColor(_colorId, Color.Lerp(slots[i].BaseFrom, _current, k));
                    if (emission) _work.SetColor(_emissionId, Color.Lerp(slots[i].EmissionFrom, _current * 2f, k));
                    renderer.SetPropertyBlock(_work, i);
                }
            }
        }

        /// <summary>Puts back each slot's pre-flash property block.</summary>
        void Restore()
        {
            if (_slots != null && _renderers != null)
            {
                for (var r = 0; r < _renderers.Length && r < _slots.Length; r++)
                {
                    var renderer = _renderers[r];
                    var slots = _slots[r];
                    if (renderer == null || slots == null) continue;

                    var count = Mathf.Min(slots.Length, renderer.sharedMaterials.Length);
                    for (var i = 0; i < count; i++)
                        renderer.SetPropertyBlock(slots[i].Original, i);
                }
            }

            _slots = null;
            _age = -1f;
        }
    }
}
