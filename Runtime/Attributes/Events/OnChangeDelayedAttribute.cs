using System.Runtime.CompilerServices;

namespace UnnamedUiToolkit
{
    /// <summary>
    /// Like OnChange, but text and number fields wait until the user presses enter or leaves the field.
    /// Other controls have nothing to wait for, so they work like OnChange.
    /// </summary>
    public class OnChangeDelayedAttribute : OnChangeAttribute
    {
        public OnChangeDelayedAttribute(string methodName, [CallerLineNumber] int line = 0) : base(methodName, line) { }
    }
}
