using System;
using UnityEngine;
using UnnamedUiToolkit;

/// <summary>
/// A serialized class. Attributes work inside it, and its callbacks and buttons use its own members.
/// </summary>
[Serializable]
internal class TestSettings
{
    [HowToTest("Change Source: Counter goes up by one, and Ctrl+Z reverts both.")]
    [OnChange(nameof(SourceChanged))]
    public int Source;

    [ReadOnly]
    public int Counter;

    [HowToTest("Same thing one level deeper, and in a struct.")]
    public TestRange Range;

    private void SourceChanged()
    {
        Counter++;
    }

    [Button]
    private void ResetCounter()
    {
        Counter = 0;
    }
}
