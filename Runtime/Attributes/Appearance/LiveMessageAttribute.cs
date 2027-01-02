using System;
using System.Runtime.CompilerServices;

namespace UnnamedUiToolkit
{
    /// <summary>
    /// Like [Message], but the text comes from another member and is kept up to date.
    /// That member can be a string, an <see cref="InspectorMessage"/> or several of them.
    /// Nothing is shown while it is null or empty.
    /// </summary>
    [AttributeUsage(AttributeTargets.Class | AttributeTargets.Struct | AttributeTargets.Field | AttributeTargets.Property | AttributeTargets.Method, Inherited = true)]
    public class LiveMessageAttribute : UnnamedUiToolkitAttribute
    {
        /// <summary>A field, a property or a method without parameters.</summary>
        public string MemberName { get; }

        /// <summary>Only for strings, an <see cref="InspectorMessage"/> has its own.</summary>
        public MessageLevel Level { get; }

        public LiveMessageAttribute(string memberName, MessageLevel level = MessageLevel.Info, [CallerLineNumber] int line = 0) : base(line)
        {
            MemberName = memberName;
            Level = level;
        }
    }
}
