using System;
using System.Runtime.CompilerServices;

namespace UnnamedUiToolkit
{
    /// <summary>
    /// Puts this member and the ones after it in a box with a title, until the next [Group] or the end of the class.
    /// Inherit from it to use the same group in several places.
    /// </summary>
    [AttributeUsage(AttributeTargets.Field | AttributeTargets.Property | AttributeTargets.Method, Inherited = true)]
    public class GroupAttribute : UnnamedUiToolkitAttribute
    {
        public string Title { get; }
        /// <summary>Shown over the title, which gets a help icon.</summary>
        public string Tooltip { get; set; }
        /// <summary>Color of the edge, for example "#59C08A". Gray without it.</summary>
        public string Accent { get; set; }
        /// <summary>It can be opened and closed, and starts closed. For settings that few people need.</summary>
        public bool IsFoldable { get; set; }

        public GroupAttribute(string title, [CallerLineNumber] int line = 0) : base(line) => Title = title;
    }
}
