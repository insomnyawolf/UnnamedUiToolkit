using System.Runtime.CompilerServices;

namespace UnnamedUiToolkit
{
    /// <summary>
    /// Runs a method after the user, a button or another callback changes this member.
    /// The method can take nothing, (newValue), (oldValue, newValue) or a MemberChange.
    /// </summary>
    public class OnChangeAttribute : UnnamedUiToolkitValueAttribute
    {
        public string MethodName { get; }
        public OnChangeAttribute(string methodName, [CallerLineNumber] int line = 0) : base(line) => MethodName = methodName;
    }
}
