using UnnamedUiToolkit;

/// <summary>
/// Not serialized, and it contains itself. Nothing is created until the user asks for it.
/// </summary>
internal class TestNode
{
    [Show]
    public string Label { get; set; }

    [Show]
    public int LabelLength => Label?.Length ?? 0;

    [Show]
    public TestNode Next { get; set; }
}
