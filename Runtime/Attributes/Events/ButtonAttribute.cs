using System;
using System.Runtime.CompilerServices;

namespace UnnamedUiToolkit
{
    /// <summary>Draws a button that runs this parameterless method.</summary>
    [AttributeUsage(AttributeTargets.Method, Inherited = true)]
    public class ButtonAttribute : UnnamedUiToolkitAttribute
    {
        public ButtonAttribute([CallerLineNumber] int line = 0) : base(line) { }
    }
}
