using System.Runtime.CompilerServices;

namespace UnnamedUiToolkit
{
    /// <summary>
    /// Runs a method after undo, redo or a script changes this member, while the inspector is open.
    /// The method can take nothing, (newValue), (oldValue, newValue) or a MemberChange.
    /// </summary>
    public class OnExternalChangeAttribute : UnnamedUiToolkitValueAttribute
    {
        public string MethodName { get; }
        public OnExternalChangeAttribute(string methodName, [CallerLineNumber] int line = 0) : base(line) => MethodName = methodName;
    }
}
