using UnityEngine;
using UnityEngine.UIElements;
using UnnamedUiToolkit;

/// <summary>
/// Draws HowToTestAttribute as a small text above the member.
/// </summary>
internal class HowToTestDrawer : AttributeDrawer<HowToTestAttribute>
{
    public override VisualElement Before(HowToTestAttribute howToTest, DrawContext context)
    {
        var instructions = new Label(howToTest.Instructions);

        instructions.style.whiteSpace = WhiteSpace.Normal;
        instructions.style.unityFontStyleAndWeight = FontStyle.Italic;
        instructions.style.opacity = 0.7f;
        instructions.style.marginTop = 6;
        instructions.style.marginLeft = 3;

        return instructions;
    }
}
