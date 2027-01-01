using UnityEngine;
using UnityEngine.UIElements;
using UnnamedUiToolkit;

/// <summary>
/// Draws SampleHeaderAttribute. The toolkit finds this class by itself, there is nothing to register.
/// </summary>
internal class SampleHeaderDrawer : AttributeDrawer<SampleHeaderAttribute>
{
    private static readonly Color AccentColor = new Color(0.35f, 0.6f, 0.95f);

    public override VisualElement Before(SampleHeaderAttribute header, DrawContext context)
    {
        var container = CreateContainer();
        var title = CreateTitle(header.Title);

        container.Add(title);

        if (string.IsNullOrEmpty(header.Description)) return container;

        var description = CreateDescription(header.Description);

        container.Add(description);

        return container;
    }

    private static VisualElement CreateContainer()
    {
        var container = new VisualElement();

        container.style.paddingLeft = 8;
        container.style.marginTop = 4;
        container.style.marginBottom = 8;
        container.style.borderLeftWidth = 3;
        container.style.borderLeftColor = AccentColor;

        return container;
    }

    private static Label CreateTitle(string text)
    {
        var title = new Label(text);

        title.style.fontSize = 16;
        title.style.unityFontStyleAndWeight = FontStyle.Bold;

        return title;
    }

    private static Label CreateDescription(string text)
    {
        var description = new Label(text);

        description.style.whiteSpace = WhiteSpace.Normal;
        description.style.opacity = 0.7f;

        return description;
    }
}
