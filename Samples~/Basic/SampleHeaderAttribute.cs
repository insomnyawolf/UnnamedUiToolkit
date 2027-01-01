using System;

/// <summary>
/// Example of a custom attribute. How it looks is defined by SampleHeaderDrawer, in the Editor folder.
/// </summary>
[AttributeUsage(AttributeTargets.Class, Inherited = true)]
internal class SampleHeaderAttribute : Attribute
{
    public string Title { get; }
    public string Description { get; set; }

    public SampleHeaderAttribute(string title)
    {
        Title = title;
    }
}
