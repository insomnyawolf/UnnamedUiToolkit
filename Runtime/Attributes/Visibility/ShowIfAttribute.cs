using System.Runtime.CompilerServices;

namespace UnnamedUiToolkit
{
    /// <summary>
    /// Only visible while another member has a value. It keeps its own value, and its events still work.
    /// Without a value the other member has to be a bool. Use false as the value for the opposite.
    /// </summary>
    public class ShowIfAttribute : ConditionAttribute
    {
        /// <summary>True when it doesn't depend on another member and is never visible.</summary>
        public bool IsAlwaysHidden { get; }

        // The value is optional instead of another constructor, because then a number would be taken as the line
        public ShowIfAttribute(string memberName, object expectedValue = null, [CallerLineNumber] int line = 0)
            : base(memberName, expectedValue, line) { }

        public ShowIfAttribute(bool isVisible, [CallerLineNumber] int line = 0)
            : base(null, null, line)
        {
            IsAlwaysHidden = !isVisible;
        }
    }
}
