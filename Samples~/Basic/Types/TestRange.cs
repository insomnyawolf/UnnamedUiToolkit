using System;
using UnityEngine;
using UnnamedUiToolkit;

/// <summary>
/// Structs work like classes. Here each value pushes the other one, so the range is always valid.
/// </summary>
[Serializable]
internal struct TestRange
{
    // Delayed because writing "10" goes through "1" first, and that would already push the other value
    [HowToTest("Set Minimum above Maximum, or Maximum below Minimum: the other one follows when you press enter, without a loop warning.")]
    [OnChangeDelayed(nameof(MinimumChanged))]
    public float Minimum;

    [OnChangeDelayed(nameof(MaximumChanged))]
    public float Maximum;

    [HowToTest("Not serialized, but Center moves both ends and Ctrl+Z reverts them. Length only shows the result.")]
    [Show]
    public float Center
    {
        get => (Minimum + Maximum) / 2;
        set
        {
            var distance = value - Center;

            Minimum += distance;
            Maximum += distance;
        }
    }

    [Show]
    public float Length => Maximum - Minimum;

    private void MinimumChanged()
    {
        Maximum = Mathf.Max(Minimum, Maximum);
    }

    private void MaximumChanged()
    {
        Minimum = Mathf.Min(Minimum, Maximum);
    }
}
