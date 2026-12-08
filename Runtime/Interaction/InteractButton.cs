using UnityEngine;

namespace StuMillman.Toolkit.Interaction
{
    /// <summary>A push button: animates in and out, with a cooldown. Hook up what it does with On Interact.</summary>
    [AddComponentMenu("Toolkit/Interaction/Button")]
    public class InteractButton : Interactable
    {
        [Header("Button")]
        [Tooltip("The part that moves when pressed. Defaults to this transform.")]
        public Transform buttonPart;

        [Tooltip("Local offset when fully pressed.")]
        public Vector3 pressOffset = new(0f, 0f, 0.03f);

        [Min(0.01f)] public float pressTime = 0.2f;

        [Tooltip("Seconds before it can be pressed again.")]
        [Min(0f)] public float cooldown = 0.5f;

        Vector3 _rest;
        float _lastPressed = float.NegativeInfinity;
        float _anim = -1f;

        void Awake()
        {
            if (buttonPart == null) buttonPart = transform;
            _rest = buttonPart.localPosition;
        }

        public override bool CanInteract(Interactor interactor) =>
            base.CanInteract(interactor) && Time.time - _lastPressed >= cooldown;

        protected override bool OnInteract(Interactor interactor)
        {
            _lastPressed = Time.time;
            _anim = 0f;
            return true;
        }

        void Update()
        {
            if (_anim < 0f) return;
            _anim += Time.deltaTime / pressTime;
            var t = Mathf.Clamp01(_anim);
            var depth = t < 0.5f ? t * 2f : (1f - t) * 2f;
            buttonPart.localPosition = _rest + pressOffset * depth;
            if (_anim >= 1f) _anim = -1f;
        }

        protected override void Reset() => prompt = "Press";
    }
}
