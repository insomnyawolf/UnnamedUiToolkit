using System;

namespace UnnamedUiToolkit
{
    [AttributeUsage(AttributeTargets.Field | AttributeTargets.Property, Inherited = true, AllowMultiple = false)]
    public abstract class UnnamedUiToolkitValueAttribute : UnnamedUiToolkitAttribute
    {
        protected UnnamedUiToolkitValueAttribute(int line) : base(line) { }
    }
}
