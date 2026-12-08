using UnityEngine;

namespace StuMillman.Toolkit.Data
{
    [CreateAssetMenu(menuName = "Toolkit/Variables/Int", fileName = "IntVariable", order = 0)]
    public class IntVariable : Variable<int>
    {
        public void Add(int amount) => Value += amount;
    }
}
