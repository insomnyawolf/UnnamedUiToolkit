using System;
using System.Runtime.CompilerServices;

namespace UnnamedUiToolkit
{
    /// <summary>Visible, but it can only be changed from code.</summary>
    [AttributeUsage(AttributeTargets.Field | AttributeTargets.Property, Inherited = true)]
    public class ReadOnlyAttribute : UnnamedUiToolkitValueAttribute
    {
        public ReadOnlyAttribute([CallerLineNumber] int line = 0) : base(line) { }
    }
}
