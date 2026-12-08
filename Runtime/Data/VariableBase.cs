using System;
using System.Collections.Generic;
using UnityEngine;

namespace StuMillman.Toolkit.Data
{
    /// <summary>Non-generic base for <see cref="Variable{T}"/> (used by the inspector).</summary>
    public abstract class VariableBase : ScriptableObject
    {
        [TextArea, Tooltip("Notes for designers. Not used at runtime.")]
        public string description;

        public abstract object BoxedValue { get; }

        /// <summary>Sets the value back to its initial value.</summary>
        public abstract void ResetValue();

#if UNITY_EDITOR
        // Assets keep runtime changes in the Editor, so reset when entering Play Mode
        // (also needed when domain reload is disabled).
        protected virtual void OnEnable()
        {
            ResetValue();
            UnityEditor.EditorApplication.playModeStateChanged += OnPlayModeChanged;
        }

        protected virtual void OnDisable() => UnityEditor.EditorApplication.playModeStateChanged -= OnPlayModeChanged;

        void OnPlayModeChanged(UnityEditor.PlayModeStateChange change)
        {
            if (change == UnityEditor.PlayModeStateChange.ExitingEditMode) ResetValue();
        }
#else
        protected virtual void OnEnable() => ResetValue();
        protected virtual void OnDisable() { }
#endif
    }

    /// <summary>
    /// A value stored in an asset so scenes, prefabs and UI can share it without references to each other.
    /// Resets to <c>initialValue</c> when Play Mode starts.
    /// <code>
    /// [SerializeField] FloatVariable playerHealth;
    /// playerHealth.Value -= 10f;
    /// playerHealth.Changed += v => bar.value = v;
    /// </code>
    /// </summary>
    public abstract class Variable<T> : VariableBase
    {
        [Tooltip("Value at the start of Play Mode / the game.")]
        public T initialValue;

        [NonSerialized] T _value;

        /// <summary>Raised with the new value when it changes.</summary>
        public event Action<T> Changed;

        public T Value
        {
            get => _value;
            set
            {
                if (EqualityComparer<T>.Default.Equals(_value, value)) return;
                _value = value;
                Changed?.Invoke(value);
            }
        }

        public override object BoxedValue => _value;

        public override void ResetValue()
        {
            _value = initialValue;
            Changed?.Invoke(_value);
        }

        public static implicit operator T(Variable<T> variable) => variable != null ? variable.Value : default;
    }
}
