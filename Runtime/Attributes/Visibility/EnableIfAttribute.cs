using System.Runtime.CompilerServices;

namespace UnnamedUiToolkit
{
    /// <summary>
    /// Only editable while another member has a value.
    /// Without a value the other member has to be a bool. Use false as the value for the opposite.
    /// </summary>
    public class EnableIfAttribute : ConditionAttribute
    {
        // A single constructor, because with two of them a number would be taken as the line
        public EnableIfAttribute(string memberName, object expectedValue = null, [CallerLineNumber] int line = 0)
            : base(memberName, expectedValue, line) { }
    }
}
