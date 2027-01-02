using System;
using System.Runtime.CompilerServices;

namespace UnnamedUiToolkit
{
    /// <summary>Like [Options], but with a search field. For long lists.</summary>
    [AttributeUsage(AttributeTargets.Field | AttributeTargets.Property, Inherited = true)]
    public class SearchableOptionsAttribute : OptionsAttribute
    {
        public SearchableOptionsAttribute(string memberName, [CallerLineNumber] int line = 0) : base(memberName, line) { }
    }
}
