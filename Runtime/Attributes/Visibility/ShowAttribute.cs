using System;
using System.Runtime.CompilerServices;

namespace UnnamedUiToolkit
{
    /// <summary>Shows a member that Unity doesn't serialize. Its value is lost on domain reload.</summary>
    [AttributeUsage(AttributeTargets.Field | AttributeTargets.Property, Inherited = true)]
    public class ShowAttribute : UnnamedUiToolkitValueAttribute
    {
        public ShowAttribute([CallerLineNumber] int line = 0) : base(line) { }
    }
}
