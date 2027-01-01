using UnityEngine;
using UnityEngine.UIElements;

namespace UnnamedUiToolkit
{
    /// <summary>
    /// Unity only shows its tooltips on serialized fields, this covers everything else.
    /// </summary>
    internal sealed class TooltipDrawer : AttributeDrawer<TooltipAttribute>
    {
        internal override bool IsDrawnByUnity => true;

        // On a class it would appear everywhere in the inspector
        internal override bool IsForMembersOnly => true;

        public override void Modify(TooltipAttribute attribute, VisualElement container, DrawContext context)
        {
            var memberElement = container.Q(context.Member.Name);
            var hoverArea = GetHoverArea(memberElement);

            hoverArea.tooltip = attribute.tooltip;
        }

        private static VisualElement GetHoverArea(VisualElement memberElement)
        {
            // Only the title of a foldout, or its members would show the same tooltip
            if (memberElement is Foldout foldout) return foldout.Q<Toggle>();

            return memberElement;
        }
    }
}
