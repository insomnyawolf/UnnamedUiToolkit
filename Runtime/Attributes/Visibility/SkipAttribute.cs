using System;
using System.Runtime.CompilerServices;

namespace UnnamedUiToolkit
{
    /// <summary>Ignored completely: not drawn and no events.</summary>
    [AttributeUsage(AttributeTargets.Field | AttributeTargets.Property | AttributeTargets.Method, Inherited = true)]
    public class SkipAttribute : UnnamedUiToolkitAttribute
    {
        public SkipAttribute([CallerLineNumber] int line = 0) : base(line) { }
    }
}
