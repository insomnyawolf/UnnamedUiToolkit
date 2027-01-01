using System;
using System.Runtime.CompilerServices;

namespace UnnamedUiToolkit
{
    /// <summary>Like Unity's [Header], but it also works on buttons and classes.</summary>
    [AttributeUsage(AttributeTargets.Class | AttributeTargets.Struct | AttributeTargets.Field | AttributeTargets.Property | AttributeTargets.Method, Inherited = true)]
    public class TitleAttribute : UnnamedUiToolkitAttribute
    {
        public string Text { get; }
        public TitleAttribute(string text, [CallerLineNumber] int line = 0) : base(line) => Text = text;
    }
}
