using UnityEngine;

namespace StuMillman.Toolkit.Data
{
    /// <summary>A runtime set of GameObjects, e.g. all enemies or all spawn points.</summary>
    [CreateAssetMenu(menuName = "Toolkit/Runtime Set", fileName = "GameObjectSet", order = 2)]
    public class GameObjectSet : RuntimeSet<GameObject>
    {
        /// <summary>The closest member to a position, or null.</summary>
        public GameObject Closest(Vector3 position)
        {
            GameObject best = null;
            var bestDistance = float.MaxValue;
            foreach (var item in Items)
            {
                if (item == null) continue;
                var d = (item.transform.position - position).sqrMagnitude;
                if (d < bestDistance)
                {
                    bestDistance = d;
                    best = item;
                }
            }

            return best;
        }
    }
}
