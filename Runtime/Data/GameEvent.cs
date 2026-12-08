using System;
using UnityEngine;

namespace StuMillman.Toolkit.Data
{
    /// <summary>Non-generic base for events (used by the inspector).</summary>
    public abstract class GameEventBase : ScriptableObject
    {
        [TextArea, Tooltip("When this event is raised. Notes for designers.")]
        public string description;

        [Tooltip("Log to the Console each time this is raised.")]
        public bool log;

        public abstract int ListenerCount { get; }
    }

    /// <summary>
    /// An event stored in an asset. Raise it from anywhere; listen in code or with a GameEventListener component.
    /// <code>
    /// [SerializeField] GameEvent playerDied;
    /// playerDied.Raise();
    /// playerDied.Raised += OnPlayerDied;
    /// </code>
    /// </summary>
    [CreateAssetMenu(menuName = "Toolkit/Events/Game Event", fileName = "GameEvent", order = 1)]
    public class GameEvent : GameEventBase
    {
        public event Action Raised;

        public override int ListenerCount => Raised?.GetInvocationList().Length ?? 0;

        public void Raise()
        {
            if (log) Debug.Log($"[GameEvent] {name}", this);
            Raised?.Invoke();
        }

        void OnDisable() => Raised = null;
    }

    /// <summary>An event with a value. Create concrete types like <see cref="IntEvent"/>.</summary>
    public abstract class GameEvent<T> : GameEventBase
    {
        public event Action<T> Raised;

        public override int ListenerCount => Raised?.GetInvocationList().Length ?? 0;

        public void Raise(T value)
        {
            if (log) Debug.Log($"[GameEvent] {name}: {value}", this);
            Raised?.Invoke(value);
        }

        void OnDisable() => Raised = null;
    }
}
