using System;
using System.Collections.Generic;
using UnityEngine;

namespace StuMillman.Toolkit.Data
{
    /// <summary>
    /// A list of live objects stored in an asset (e.g. all enemies). Objects add themselves with
    /// <see cref="RuntimeSetMember"/> or by calling Add/Remove. Cleared when Play Mode starts.
    /// </summary>
    public abstract class RuntimeSet<T> : ScriptableObject
    {
        [TextArea] public string description;

        readonly List<T> _items = new();

        public event Action<T> Added;
        public event Action<T> Removed;

        public IReadOnlyList<T> Items => _items;
        public int Count => _items.Count;

        public void Add(T item)
        {
            if (item == null || _items.Contains(item)) return;
            _items.Add(item);
            Added?.Invoke(item);
        }

        public void Remove(T item)
        {
            if (_items.Remove(item)) Removed?.Invoke(item);
        }

        public bool Contains(T item) => _items.Contains(item);

        public void Clear() => _items.Clear();

#if UNITY_EDITOR
        void OnEnable() => UnityEditor.EditorApplication.playModeStateChanged += OnPlayModeChanged;
        void OnDisable() => UnityEditor.EditorApplication.playModeStateChanged -= OnPlayModeChanged;

        void OnPlayModeChanged(UnityEditor.PlayModeStateChange change)
        {
            if (change == UnityEditor.PlayModeStateChange.ExitingEditMode) _items.Clear();
        }
#endif
    }
}
