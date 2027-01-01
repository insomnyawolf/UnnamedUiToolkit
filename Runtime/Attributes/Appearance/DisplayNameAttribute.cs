using System;
using System.Runtime.CompilerServices;

namespace UnnamedUiToolkit
{
    /// <summary>Replaces the label, exactly as written.</summary>
    [AttributeUsage(AttributeTargets.Field | AttributeTargets.Property | AttributeTargets.Method, Inherited = true)]
    public class DisplayNameAttribute : UnnamedUiToolkitAttribute
    {
        public string Name { get; }
        public DisplayNameAttribute(string name, [CallerLineNumber] int line = 0) : base(line) => Name = name;
    }
}
