using UnityEngine.UIElements;

namespace UnnamedUiToolkit
{
    internal sealed class DescriptionDrawer : AttributeDrawer<DescriptionAttribute>
    {
        private const float Opacity = 0.7f;

        /// <summary>Where Unity starts the labels of the fields.</summary>
        private const float LabelOffset = 4;

        public override VisualElement After(DescriptionAttribute attribute, DrawContext context)
        {
            var description = new Label(attribute.Text);

            description.style.whiteSpace = WhiteSpace.Normal;
            description.style.opacity = Opacity;
            description.style.marginLeft = LabelOffset;
            description.style.marginBottom = 4;

            return description;
        }
    }
}
