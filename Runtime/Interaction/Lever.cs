using StuMillman.Toolkit.Data;
using UnityEngine;
using UnityEngine.Events;

namespace StuMillman.Toolkit.Interaction
{
    /// <summary>An on/off lever. Rotates its handle around local X, raises events and can write to a BoolVariable.</summary>
    [AddComponentMenu("Toolkit/Interaction/Lever")]
    public class Lever : Interactable
    {
        [Header("Lever")]
        [Tooltip("The handle that rotates. Defaults to this transform.")]
        public Transform handle;

        [Tooltip("Handle angle either side of its rest rotation.")]
        public float angle = 35f;

        [Min(0.01f)] public float duration = 0.3f;

        public bool isOn;

        [Tooltip("Optional. Kept in sync with the lever state.")]
        public BoolVariable state;

        public string turnOnPrompt = "Pull";
        public string turnOffPrompt = "Pull";

        public UnityEvent onTurnedOn = new();
        public UnityEvent onTurnedOff = new();

        Quaternion _rest;
        float _t;

        public override string PromptText => isOn ? turnOffPrompt : turnOnPrompt;

        void Awake()
        {
            if (handle == null) handle = transform;
            _rest = handle.localRotation;
            _t = isOn ? 1f : 0f;
            Apply();
        }

        void Start()
        {
            if (state != null) state.Value = isOn;
        }

        protected override bool OnInteract(Interactor interactor)
        {
            Set(!isOn);
            return true;
        }

        /// <summary>Sets the state (animates, updates the variable and raises the event).</summary>
        public void Set(bool on)
        {
            if (on == isOn) return;
            isOn = on;
            if (state != null) state.Value = on;
            (on ? onTurnedOn : onTurnedOff).Invoke();
        }

        void Update()
        {
            var target = isOn ? 1f : 0f;
            if (Mathf.Approximately(_t, target)) return;
            _t = Mathf.MoveTowards(_t, target, Time.deltaTime / duration);
            Apply();
        }

        void Apply() =>
            handle.localRotation = _rest * Quaternion.Euler(Mathf.Lerp(-angle, angle, Mathf.SmoothStep(0f, 1f, _t)), 0f, 0f);

        protected override void Reset() => prompt = "Pull";
    }
}
