using System;
using System.Runtime.CompilerServices;

namespace UnnamedUiToolkit
{
    /// <summary>A small text below the member, for what has to be clear without a tooltip.</summary>
    [AttributeUsage(AttributeTargets.Field | AttributeTargets.Property | AttributeTargets.Method, Inherited = true)]
    public class DescriptionAttribute : UnnamedUiToolkitAttribute
    {
        public string Text { get; }
        public DescriptionAttribute(string text, [CallerLineNumber] int line = 0) : base(line) => Text = text;
    }
}
