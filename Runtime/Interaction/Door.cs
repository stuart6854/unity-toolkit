using StuMillman.Toolkit.Audio;
using UnityEngine;
using UnityEngine.Events;

namespace StuMillman.Toolkit.Interaction
{
    /// <summary>
    /// Opens and closes by rotating (on a hinge) or sliding. For rotating doors, put this on the hinge object with the
    /// door leaf extending along the hinge's +X. Can be locked, optionally unlocked by an item the Interactor holds.
    /// </summary>
    [AddComponentMenu("Toolkit/Interaction/Door")]
    public class Door : Interactable
    {
        public enum Motion { Rotate, Slide }

        [Header("Door")]
        [Tooltip("The part that moves. Defaults to this transform.")]
        public Transform door;

        public Motion motion = Motion.Rotate;

        [Tooltip("Rotate: degrees around Y when open.")]
        public float openAngle = 90f;

        [Tooltip("Slide: offset in the door's local axes when open.")]
        public Vector3 slideOffset = new(1.2f, 0f, 0f);

        [Min(0.01f)] public float duration = 0.6f;

        [Tooltip("Rotate: swing away from whoever opens it.")]
        public bool openAwayFromUser = true;

        public bool startOpen;

        [Header("Lock")]
        public bool locked;

        [Tooltip("Item that unlocks it (e.g. \"KeyCard\"). Empty = can't be unlocked by the player.")]
        public string requiredItem;

        [Tooltip("Remove the item when used to unlock.")]
        public bool consumeItem;

        public SoundCue lockedSound;

        [Header("Prompts")]
        public string openPrompt = "Open";
        public string closePrompt = "Close";
        public string lockedPrompt = "Locked";

        public UnityEvent onOpened = new();
        public UnityEvent onClosed = new();

        public bool IsOpen { get; private set; }

        Quaternion _closedRotation;
        Vector3 _closedPosition;
        float _t;
        float _sign = 1f;

        public override string PromptText => locked ? lockedPrompt : IsOpen ? closePrompt : openPrompt;

        void Awake()
        {
            if (door == null) door = transform;
            _closedRotation = door.localRotation;
            _closedPosition = door.localPosition;
            IsOpen = startOpen;
            _t = startOpen ? 1f : 0f;
            Apply();
        }

        protected override bool OnInteract(Interactor interactor)
        {
            if (locked)
            {
                if (string.IsNullOrEmpty(requiredItem) || !interactor.HasItem(requiredItem))
                {
                    if (lockedSound != null) lockedSound.Play(transform.position);
                    ShowToast(string.IsNullOrEmpty(requiredItem) ? lockedPrompt : $"Needs {requiredItem}", 2);
                    return false;
                }

                if (consumeItem) interactor.RemoveItem(requiredItem);
                locked = false;
            }

            if (IsOpen) Close();
            else Open(interactor.transform.position);
            return true;
        }

        /// <summary>Opens, swinging away from <paramref name="from"/> if given.</summary>
        public void Open(Vector3? from = null)
        {
            if (motion == Motion.Rotate && openAwayFromUser && from.HasValue)
            {
                var parentRotation = door.parent != null ? door.parent.rotation : Quaternion.identity;
                var closedForward = parentRotation * _closedRotation * Vector3.forward;
                _sign = Vector3.Dot(closedForward, from.Value - door.position) >= 0f ? 1f : -1f;
            }

            IsOpen = true;
        }

        public void Close() => IsOpen = false;

        public void Toggle()
        {
            if (IsOpen) Close();
            else Open();
        }

        void Update()
        {
            var target = IsOpen ? 1f : 0f;
            if (Mathf.Approximately(_t, target)) return;

            _t = Mathf.MoveTowards(_t, target, Time.deltaTime / duration);
            Apply();
            if (Mathf.Approximately(_t, target))
                (IsOpen ? onOpened : onClosed).Invoke();
        }

        void Apply()
        {
            var e = Mathf.SmoothStep(0f, 1f, _t);
            if (motion == Motion.Rotate)
                door.localRotation = _closedRotation * Quaternion.Euler(0f, openAngle * _sign * e, 0f);
            else
                door.localPosition = _closedPosition + _closedRotation * slideOffset * e;
        }

        protected override void Reset() => prompt = "Open";
    }
}
