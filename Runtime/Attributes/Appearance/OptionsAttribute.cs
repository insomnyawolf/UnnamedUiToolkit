using System;
using System.Runtime.CompilerServices;

namespace UnnamedUiToolkit
{
    /// <summary>
    /// A dropdown with the values that another member gives. Works on string, int, float and Unity objects.
    /// A "/" in the text of a value makes a submenu.
    /// </summary>
    [AttributeUsage(AttributeTargets.Field | AttributeTargets.Property, Inherited = true)]
    public class OptionsAttribute : UnnamedUiToolkitAttribute
    {
        /// <summary>A field, a property or a method without parameters, with a list or an array of values.</summary>
        public string MemberName { get; }

        public OptionsAttribute(string memberName, [CallerLineNumber] int line = 0) : base(line) => MemberName = memberName;
    }
}
