using System;
using System.Runtime.CompilerServices;

namespace UnnamedUiToolkit
{
    /// <summary>Lower values are drawn first. Members without it use 0.</summary>
    [AttributeUsage(AttributeTargets.Field | AttributeTargets.Property | AttributeTargets.Method, Inherited = true)]
    public class OrderAttribute : UnnamedUiToolkitAttribute
    {
        public int Order { get; }
        public OrderAttribute(int order, [CallerLineNumber] int line = 0) : base(line) => Order = order;
    }
}
