using UnityEngine;
using UnityEngine.Events;

namespace StuMillman.Toolkit.Data
{
    /// <summary>Runs UnityEvents when a <see cref="GameEvent"/> is raised, while this component is enabled.</summary>
    [AddComponentMenu("Toolkit/Events/Game Event Listener")]
    public class GameEventListener : MonoBehaviour
    {
        public GameEvent gameEvent;
        public UnityEvent response = new();

        void OnEnable()
        {
            if (gameEvent != null) gameEvent.Raised += OnRaised;
        }

        void OnDisable()
        {
            if (gameEvent != null) gameEvent.Raised -= OnRaised;
        }

        void OnRaised() => response.Invoke();
    }

    /// <summary>Base for typed listeners like <see cref="IntEventListener"/>.</summary>
    public abstract class GameEventListener<T, TEvent> : MonoBehaviour where TEvent : GameEvent<T>
    {
        public TEvent gameEvent;
        public UnityEvent<T> response = new();

        void OnEnable()
        {
            if (gameEvent != null) gameEvent.Raised += OnRaised;
        }

        void OnDisable()
        {
            if (gameEvent != null) gameEvent.Raised -= OnRaised;
        }

        void OnRaised(T value) => response.Invoke(value);
    }
}
