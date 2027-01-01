using System;

namespace UnnamedUiToolkit
{
    /// <summary>Base of the attributes that depend on the value of another member of the same class.</summary>
    [AttributeUsage(AttributeTargets.Field | AttributeTargets.Property | AttributeTargets.Method, Inherited = true)]
    public abstract class ConditionAttribute : UnnamedUiToolkitAttribute
    {
        /// <summary>A field, a property or a method without parameters.</summary>
        public string MemberName { get; }

        /// <summary>The condition is met when the member has this value. Null means true.</summary>
        public object ExpectedValue { get; }

        protected ConditionAttribute(string memberName, object expectedValue, int line) : base(line)
        {
            MemberName = memberName;
            ExpectedValue = expectedValue;
        }
    }
}
