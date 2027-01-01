using System;
using System.Collections.Generic;
using UnnamedUiToolkit;

/// <summary>
/// Everything here is wrong on purpose. Each mistake shows an error and the rest keeps working.
/// </summary>
internal class TestMistakes
{
    [OnChange("MethodThatDoesNotExist")]
    public int CallbackWithTypo;

    [OnChange(nameof(ThrowError))]
    [HowToTest("Change it: an error box appears at the top of the inspector and in the console.")]
    public int CallbackThatFails;

    [Show]
    public int WithoutGetter { set { } }

    [Show]
    [HowToTest("There is no control for dictionaries, so it only shows its type.")]
    public Dictionary<string, int> UnsupportedType = new Dictionary<string, int>();

    [HowToTest("This one is fine, and it still works.")]
    [Show]
    public int StillWorks;

    [Button]
    private void ButtonWithParameters(int parameter) { }

    private void ThrowError()
    {
        throw new InvalidOperationException("This error is part of the test");
    }
}
