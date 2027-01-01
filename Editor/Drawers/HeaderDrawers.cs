using UnityEngine;
using UnityEngine.UIElements;

namespace UnnamedUiToolkit
{
    // Unity only draws its own decorators on serialized fields, these cover everything else

    internal sealed class HeaderDrawer : AttributeDrawer<HeaderAttribute>
    {
        internal override bool IsDrawnByUnity => true;

        public override VisualElement Before(HeaderAttribute attribute, DrawContext context) => Create(attribute.header);

        internal static VisualElement Create(string text)
        {
            var label = new Label(text);

            // Same look as Unity's
            label.AddToClassList("unity-header-drawer__label");

            return label;
        }
    }

    internal sealed class SpaceDrawer : AttributeDrawer<SpaceAttribute>
    {
        internal override bool IsDrawnByUnity => true;

        public override VisualElement Before(SpaceAttribute attribute, DrawContext context)
        {
            var space = new VisualElement();

            space.AddToClassList("unity-space-drawer");
            space.style.height = attribute.height;

            return space;
        }
    }

    internal sealed class TitleDrawer : AttributeDrawer<TitleAttribute>
    {
        public override VisualElement Before(TitleAttribute attribute, DrawContext context) => HeaderDrawer.Create(attribute.Text);
    }
}
