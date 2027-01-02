using System;
using System.Runtime.CompilerServices;
using UnnamedUiToolkit;

/// <summary>
/// Example of a banner with its own style. SampleHeaderDrawer, in the Editor folder, changes its design.
/// Without that class it would look like any other [Banner].
/// </summary>
[AttributeUsage(AttributeTargets.Class, Inherited = true)]
internal class SampleHeaderAttribute : BannerAttribute
{
    /// <summary>Written at the right side.</summary>
    public string Version { get; set; }

    public SampleHeaderAttribute(string title, [CallerLineNumber] int line = 0) : base(title, line)
    {
        Accent = "#5999F2";
    }
}
