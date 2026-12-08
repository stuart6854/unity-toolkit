using System;
using UnityEngine;

namespace StuMillman.Toolkit.Data
{
    /// <summary>Non-generic base so the inspector drawer can find all reference types.</summary>
    [Serializable]
    public abstract class ReferenceBase
    {
        [Tooltip("Use the constant value instead of a variable asset.")]
        public bool useConstant = true;
    }

    /// <summary>
    /// A field that is either a constant or a <see cref="Variable{T}"/> asset, chosen in the Inspector.
    /// <code>
    /// public FloatReference speed = new(5f);
    /// transform.position += dir * speed.Value * Time.deltaTime;
    /// </code>
    /// </summary>
    [Serializable]
    public abstract class Reference<T, TVariable> : ReferenceBase where TVariable : Variable<T>
    {
        public T constant;
        public TVariable variable;

        protected Reference() { }

        protected Reference(T value)
        {
            useConstant = true;
            constant = value;
        }

        public T Value
        {
            get => useConstant || variable == null ? constant : variable.Value;
            set
            {
                if (useConstant || variable == null) constant = value;
                else variable.Value = value;
            }
        }

        public override string ToString() => Value?.ToString() ?? "";
    }

    [Serializable] public class FloatReference : Reference<float, FloatVariable>
    {
        public FloatReference() { }
        public FloatReference(float value) : base(value) { }
        public static implicit operator float(FloatReference r) => r?.Value ?? 0f;
    }

    [Serializable] public class IntReference : Reference<int, IntVariable>
    {
        public IntReference() { }
        public IntReference(int value) : base(value) { }
        public static implicit operator int(IntReference r) => r?.Value ?? 0;
    }

    [Serializable] public class BoolReference : Reference<bool, BoolVariable>
    {
        public BoolReference() { }
        public BoolReference(bool value) : base(value) { }
        public static implicit operator bool(BoolReference r) => r?.Value ?? false;
    }

    [Serializable] public class StringReference : Reference<string, StringVariable>
    {
        public StringReference() { }
        public StringReference(string value) : base(value) { }
        public static implicit operator string(StringReference r) => r?.Value;
    }

    [Serializable] public class Vector3Reference : Reference<Vector3, Vector3Variable>
    {
        public Vector3Reference() { }
        public Vector3Reference(Vector3 value) : base(value) { }
        public static implicit operator Vector3(Vector3Reference r) => r?.Value ?? Vector3.zero;
    }
}
