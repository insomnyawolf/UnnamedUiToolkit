using System;
using System.Runtime.CompilerServices;

namespace UnnamedUiToolkit
{
    /// <summary>
    /// Shows the members of a nested object directly, without a foldout or a label.
    /// Use [Title] when it needs one.
    /// </summary>
    [AttributeUsage(AttributeTargets.Field | AttributeTargets.Property, Inherited = true)]
    public class InlineAttribute : UnnamedUiToolkitAttribute
    {
        public InlineAttribute([CallerLineNumber] int line = 0) : base(line) { }
    }
}
