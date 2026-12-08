using UnityEngine;

namespace StuMillman.Toolkit.Data
{
    [CreateAssetMenu(menuName = "Toolkit/Variables/Float", fileName = "FloatVariable", order = 0)]
    public class FloatVariable : Variable<float>
    {
        public void Add(float amount) => Value += amount;
    }
}
