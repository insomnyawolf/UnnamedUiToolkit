using System;
using System.Runtime.CompilerServices;

namespace UnnamedUiToolkit
{
    /// <summary>Always use Unity's own drawer, ignoring toolkit attributes inside the value.</summary>
    [AttributeUsage(AttributeTargets.Field | AttributeTargets.Property, Inherited = true)]
    public class DefaultSerializerAttribute : UnnamedUiToolkitValueAttribute
    {
        public DefaultSerializerAttribute([CallerLineNumber] int line = 0) : base(line) { }
    }
}
