using System;
using System.Diagnostics;
using System.Runtime.CompilerServices;

namespace UnnamedUiToolkit
{
    /// <summary>
    /// Put it on a component or ScriptableObject to draw it with this toolkit.
    /// It is also the base of every other attribute. Usages are stripped from player builds.
    /// </summary>
    [Conditional("UNITY_EDITOR")]
    [AttributeUsage(AttributeTargets.All, Inherited = true, AllowMultiple = false)]
    public class UnnamedUiToolkitAttribute : Attribute
    {
        /// <summary>Source line, used to keep buttons and properties in declaration order.</summary>
        public int Line { get; }

        // Derived attributes must forward the line, or it would be the line of their own constructor
        public UnnamedUiToolkitAttribute([CallerLineNumber] int line = 0) => Line = line;
    }
}
