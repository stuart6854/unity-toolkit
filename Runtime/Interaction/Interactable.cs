using System.Collections.Generic;
using StuMillman.Toolkit.Audio;
using StuMillman.Toolkit.Data;
using UnityEngine;
using UnityEngine.Events;

namespace StuMillman.Toolkit.Interaction
{
    /// <summary>
    /// Something an <see cref="Interactor"/> can use. Needs a collider (on this object or a child) for look-at
    /// targeting. Subclass and override <see cref="OnInteract"/>, or use the UnityEvent.
    /// </summary>
    [AddComponentMenu("Toolkit/Interaction/Interactable")]
    public class Interactable : MonoBehaviour
    {
        static readonly List<Interactable> Active = new();

        /// <summary>All enabled interactables (used for proximity targeting).</summary>
        public static IReadOnlyList<Interactable> All => Active;

        [Tooltip("Verb shown in the prompt, e.g. \"Open\", \"Pick up\", \"Talk\".")]
        public string prompt = "Use";

        [Tooltip("Seconds the interact button must be held. 0 = press.")]
        [Min(0f)] public float holdDuration;

        [Tooltip("Can be used right now.")]
        public bool interactable = true;

        [Tooltip("Played when used. Optional.")]
        public SoundCue sound;

        [Tooltip("Toast shown when used. Optional. {name} is replaced with this object's name.")]
        public string toast;

        [Tooltip("Raised when used. Optional.")]
        public GameEvent raiseEvent;

        public UnityEvent<Interactor> onInteract = new();

        /// <summary>Prompt text for the current state (doors return Open/Close, etc).</summary>
        public virtual string PromptText => prompt;

        /// <summary>Whether this interactor can use it now.</summary>
        public virtual bool CanInteract(Interactor interactor) => interactable && isActiveAndEnabled;

        /// <summary>
        /// Uses it, if allowed. When <see cref="OnInteract"/> succeeds, plays the sound, shows the toast and raises events.
        /// Returns whether it succeeded.
        /// </summary>
        public bool Interact(Interactor interactor)
        {
            if (!CanInteract(interactor)) return false;
            if (!OnInteract(interactor)) return false;

            if (sound != null) sound.Play(transform.position);
            if (!string.IsNullOrEmpty(toast)) ShowToast(FormatToast(toast));
            if (raiseEvent != null) raiseEvent.Raise();
            onInteract.Invoke(interactor);
            return true;
        }

        /// <summary>The behaviour. Return false if nothing happened (e.g. locked) to skip the sound, toast and events.</summary>
        protected virtual bool OnInteract(Interactor interactor) => true;

        /// <summary>Fills placeholders in the toast. {name} = this object's name.</summary>
        protected virtual string FormatToast(string text) => text.Replace("{name}", name);

        /// <summary>Shows a toast if UI Toolkit is available.</summary>
        protected static void ShowToast(string text, int type = 0)
        {
#if TOOLKIT_UITOOLKIT
            StuMillman.Toolkit.UI.Toasts.Show(text, (StuMillman.Toolkit.UI.ToastType)type);
#endif
        }

        protected virtual void Reset() { }

        protected virtual void OnEnable() => Active.Add(this);
        protected virtual void OnDisable() => Active.Remove(this);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => Active.Clear();
    }
}
