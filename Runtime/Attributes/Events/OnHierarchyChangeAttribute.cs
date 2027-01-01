using System;
using System.Runtime.CompilerServices;

namespace UnnamedUiToolkit
{
    /// <summary>Runs this method in edit mode when the GameObject or any of its parents change, even if it isn't selected. It can take a HierarchyChange. The component needs [UnnamedUiToolkit].</summary>
    [AttributeUsage(AttributeTargets.Method, Inherited = true)]
    public class OnHierarchyChangeAttribute : UnnamedUiToolkitAttribute
    {
        public OnHierarchyChangeAttribute([CallerLineNumber] int line = 0) : base(line) { }
    }
}
