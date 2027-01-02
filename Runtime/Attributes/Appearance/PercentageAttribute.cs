using System;
using System.Runtime.CompilerServices;
using UnityEngine;

namespace UnnamedUiToolkit
{
    /// <summary>
    /// Like [Range], but shows the number as a percentage: 0.5 is shown as 50%.
    /// Only works on float and double.
    /// </summary>
    [AttributeUsage(AttributeTargets.Field | AttributeTargets.Property, Inherited = true)]
    public class PercentageAttribute : PropertyAttribute
    {
        public float Min { get; }
        public float Max { get; }
        /// <summary>Source line, like the one of the other attributes. They can't share it, Unity needs another base class.</summary>
        public int Line { get; }

        /// <param name="min">as it is saved, so 0.5 for 50%.</param>
        /// <param name="max">as it is saved, so 2 for 200%.</param>
        public PercentageAttribute(float min, float max, [CallerLineNumber] int line = 0)
        {
            Min = min;
            Max = max;
            Line = line;
        }
    }
}
