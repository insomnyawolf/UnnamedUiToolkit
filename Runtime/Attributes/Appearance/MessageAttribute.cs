using System;
using System.Runtime.CompilerServices;

namespace UnnamedUiToolkit
{
    /// <summary>
    /// A box with a text above the member, or above all of them when it is on a class.
    /// Inherit from it to use the same message in several places.
    /// </summary>
    [AttributeUsage(AttributeTargets.Class | AttributeTargets.Struct | AttributeTargets.Field | AttributeTargets.Property | AttributeTargets.Method, Inherited = true)]
    public class MessageAttribute : UnnamedUiToolkitAttribute
    {
        public string Text { get; }
        public MessageLevel Level { get; }

        public MessageAttribute(string text, MessageLevel level = MessageLevel.Info, [CallerLineNumber] int line = 0) : base(line)
        {
            Text = text;
            Level = level;
        }
    }
}
