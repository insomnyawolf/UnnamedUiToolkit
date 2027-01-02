using UnityEngine.UIElements;
using UnnamedUiToolkit;

/// <summary>
/// Draws SampleHeaderAttribute. The toolkit finds this class by itself, there is nothing to register.
/// </summary>
internal class SampleHeaderDrawer : BannerDrawer<SampleHeaderAttribute>
{
    protected override VisualElement Create(SampleHeaderAttribute header, DrawContext context)
    {
        // This starts from the normal banner. Return something else for a completely different design
        var banner = base.Create(header, context);

        banner.style.borderTopRightRadius = 12;
        banner.style.borderBottomRightRadius = 12;

        if (string.IsNullOrEmpty(header.Version)) return banner;

        var version = new Label(header.Version);

        version.style.opacity = 0.7f;
        banner.Add(version);

        return banner;
    }
}
