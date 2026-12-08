using UnityEngine;

namespace StuMillman.Toolkit.Data
{
    [CreateAssetMenu(menuName = "Toolkit/Variables/Bool", fileName = "BoolVariable", order = 0)]
    public class BoolVariable : Variable<bool>
    {
        public void Toggle() => Value = !Value;
    }
}
