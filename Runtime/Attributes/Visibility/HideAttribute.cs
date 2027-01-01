using System;
using System.Runtime.CompilerServices;

namespace UnnamedUiToolkit
{
    /// <summary>Short name for [ShowIf(false)]. Not drawn, but its events still run when a callback or script changes it.</summary>
    [AttributeUsage(AttributeTargets.Field | AttributeTargets.Property, Inherited = true)]
    public class HideAttribute : ShowIfAttribute
    {
        public HideAttribute([CallerLineNumber] int line = 0) : base(false, line) { }
    }
}
