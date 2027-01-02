using UnityEngine.UIElements;
using UnnamedUiToolkit;

/// <summary>
/// Adds a text below all the members of InsoTestL0. The toolkit finds it by the type, the class needs no attribute for it.
/// </summary>
internal class SampleTypeDrawer : TypeDrawer<InsoTestL0>
{
    public override VisualElement After(InsoTestL0 target, DrawContext context)
    {
        return new HelpBox($"This is from a TypeDrawer. It knows the object that is shown: '{target.name}'.", HelpBoxMessageType.Info);
    }
}
