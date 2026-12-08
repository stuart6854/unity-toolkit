using System;
using System.Collections.Generic;
using UnityEngine;
#if TOOLKIT_INPUTSYSTEM && ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace StuMillman.Toolkit.Interaction
{
    /// <summary>
    /// Put on the player. Targets what the camera looks at within reach, else the nearest interactable in front,
    /// shows a prompt and handles press/hold input. Also holds a simple item inventory used by pickups and locked doors.
    /// </summary>
    [AddComponentMenu("Toolkit/Interaction/Interactor")]
    public class Interactor : MonoBehaviour
    {
        [Header("Targeting")]
        [Tooltip("Camera to aim with. Defaults to Camera.main.")]
        public Camera viewCamera;

        [Tooltip("Look-at: use what's under the screen centre within reach (first-person).")]
        public bool useLookAt = true;

        [Tooltip("Maximum distance from this object to the thing being used.")]
        [Min(0.1f)] public float reach = 2.5f;

        [Tooltip("Proximity: otherwise use the nearest interactable within this radius. 0 = off.")]
        [Min(0f)] public float proximityRadius = 2f;

        [Tooltip("Proximity only picks things in front of this object.")]
        public bool requireInFront = true;

        public LayerMask layers = ~0;

        [Header("Input")]
#if TOOLKIT_INPUTSYSTEM && ENABLE_INPUT_SYSTEM
        [Tooltip("Interact action. If empty, the E key / gamepad west button is used.")]
        public InputActionReference interactAction;
#else
        public KeyCode interactKey = KeyCode.E;
#endif

        [Tooltip("Action name used in the prompt, e.g. {Interact}.")]
        public string promptActionName = "Interact";

        [Tooltip("Show the on-screen prompt.")]
        public bool showPrompt = true;

        /// <summary>Current target, or null.</summary>
        public Interactable Target { get; private set; }

        /// <summary>Hold progress 0-1 for hold interactions.</summary>
        public float HoldProgress { get; private set; }

        public event Action<Interactable> TargetChanged;
        public event Action<Interactable> Interacted;

        readonly Dictionary<string, int> _items = new();
        public event Action<string, int> ItemsChanged;

        bool _holdConsumed;

        // ---------- Inventory ----------

        public int Count(string itemId) => itemId != null && _items.TryGetValue(itemId, out var n) ? n : 0;
        public bool HasItem(string itemId, int amount = 1) => Count(itemId) >= amount;

        public void AddItem(string itemId, int amount = 1)
        {
            if (string.IsNullOrEmpty(itemId) || amount == 0) return;
            var n = Mathf.Max(0, Count(itemId) + amount);
            _items[itemId] = n;
            ItemsChanged?.Invoke(itemId, n);
        }

        public bool RemoveItem(string itemId, int amount = 1)
        {
            if (!HasItem(itemId, amount)) return false;
            AddItem(itemId, -amount);
            return true;
        }

        // ---------- Update ----------

        void OnEnable()
        {
#if TOOLKIT_INPUTSYSTEM && ENABLE_INPUT_SYSTEM
            if (interactAction != null && interactAction.action != null && !interactAction.action.enabled)
                interactAction.action.Enable();
#endif
        }

        void OnDisable()
        {
            SetTarget(null);
        }

        void Update()
        {
            SetTarget(FindTarget());

            var held = IsHeld();
            if (Target == null || !held)
            {
                HoldProgress = 0f;
                if (!held) _holdConsumed = false;
            }
            else if (!_holdConsumed)
            {
                if (Target.holdDuration <= 0f)
                {
                    if (WasPressed()) Use();
                }
                else
                {
                    HoldProgress += Time.deltaTime / Target.holdDuration;
                    if (HoldProgress >= 1f) Use();
                }
            }

#if TOOLKIT_UITOOLKIT
            if (showPrompt) InteractionPrompt.Update(this);
#endif
        }

        void Use()
        {
            var target = Target;
            HoldProgress = 0f;
            _holdConsumed = true;
            target.Interact(this);
            Interacted?.Invoke(target);
        }

        /// <summary>Uses the current target from code (ignores hold time).</summary>
        public void InteractWithTarget()
        {
            if (Target != null) Use();
        }

        void SetTarget(Interactable target)
        {
            if (target == Target) return;
            Target = target;
            HoldProgress = 0f;
            TargetChanged?.Invoke(target);
#if TOOLKIT_UITOOLKIT
            if (target == null) InteractionPrompt.Hide(this);
#endif
        }

        Interactable FindTarget()
        {
            var origin = transform.position;

            if (useLookAt)
            {
                var cam = viewCamera != null ? viewCamera : Camera.main;
                if (cam != null)
                {
                    var ray = cam.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));
                    var length = reach + Vector3.Distance(cam.transform.position, origin);
                    if (Physics.Raycast(ray, out var hit, length, layers, QueryTriggerInteraction.Collide))
                    {
                        var hitTarget = hit.collider.GetComponentInParent<Interactable>();
                        if (hitTarget != null && Vector3.Distance(origin, hit.point) <= reach && hitTarget.CanInteract(this))
                            return hitTarget;
                    }
                }
            }

            if (proximityRadius <= 0f) return null;

            Interactable best = null;
            var bestScore = float.MaxValue;
            foreach (var candidate in Interactable.All)
            {
                if (candidate == null || !candidate.CanInteract(this)) continue;
                var offset = candidate.transform.position - origin;
                var distance = offset.magnitude;
                if (distance > proximityRadius) continue;
                var facing = distance > 0.01f ? Vector3.Dot(transform.forward, offset / distance) : 1f;
                if (requireInFront && facing < 0.2f) continue;
                var score = distance * (2f - facing); // prefer close and in front
                if (score < bestScore)
                {
                    bestScore = score;
                    best = candidate;
                }
            }

            return best;
        }

        bool IsHeld()
        {
#if TOOLKIT_INPUTSYSTEM && ENABLE_INPUT_SYSTEM
            if (interactAction != null && interactAction.action != null) return interactAction.action.IsPressed();
            return (Keyboard.current != null && Keyboard.current.eKey.isPressed) ||
                   (Gamepad.current != null && Gamepad.current.buttonWest.isPressed);
#elif ENABLE_LEGACY_INPUT_MANAGER
            return UnityEngine.Input.GetKey(interactKey);
#else
            return false;
#endif
        }

        bool WasPressed()
        {
#if TOOLKIT_INPUTSYSTEM && ENABLE_INPUT_SYSTEM
            if (interactAction != null && interactAction.action != null) return interactAction.action.WasPressedThisFrame();
            return (Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame) ||
                   (Gamepad.current != null && Gamepad.current.buttonWest.wasPressedThisFrame);
#elif ENABLE_LEGACY_INPUT_MANAGER
            return UnityEngine.Input.GetKeyDown(interactKey);
#else
            return false;
#endif
        }

        void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(0.3f, 0.8f, 1f, 0.5f);
            Gizmos.DrawWireSphere(transform.position, proximityRadius);
            Gizmos.color = new Color(1f, 0.8f, 0.3f, 0.5f);
            Gizmos.DrawWireSphere(transform.position, reach);
        }
    }
}
