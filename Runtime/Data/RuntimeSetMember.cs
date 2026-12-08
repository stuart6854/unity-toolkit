using UnityEngine;

namespace StuMillman.Toolkit.Data
{
    /// <summary>Adds this GameObject to runtime sets while it's enabled.</summary>
    [AddComponentMenu("Toolkit/Data/Runtime Set Member")]
    public class RuntimeSetMember : MonoBehaviour
    {
        public GameObjectSet[] sets = System.Array.Empty<GameObjectSet>();

        void OnEnable()
        {
            foreach (var set in sets)
                if (set != null) set.Add(gameObject);
        }

        void OnDisable()
        {
            foreach (var set in sets)
                if (set != null) set.Remove(gameObject);
        }
    }
}
