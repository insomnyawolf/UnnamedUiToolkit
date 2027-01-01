using System;

/// <summary>
/// Another custom attribute, this one works on any member. Shows what to do and what should happen.
/// How it looks is defined by HowToTestDrawer, in the Editor folder.
/// </summary>
[AttributeUsage(AttributeTargets.All, Inherited = true)]
internal class HowToTestAttribute : Attribute
{
    public string Instructions { get; }

    public HowToTestAttribute(string instructions)
    {
        Instructions = instructions;
    }
}
