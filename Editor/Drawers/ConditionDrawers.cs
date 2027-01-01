using System.Linq;
using UnityEngine.UIElements;

namespace UnnamedUiToolkit
{
    internal sealed class ShowIfDrawer : AttributeDrawer<ShowIfAttribute>
    {
        public override void Modify(ShowIfAttribute attribute, VisualElement container, DrawContext context)
        {
            var condition = context.Member.ShowCondition;

            // The mistake is already shown above the member
            if (condition is null) return;

            RuntimeBinding.Attach(container, Refresh, bindingName: "ShowIf");

            void Refresh()
            {
                var isVisible = context.IsMetByAny(condition);

                // The container has the titles and everything else that belongs to the member
                container.style.display = isVisible ? DisplayStyle.Flex : DisplayStyle.None;
            }
        }
    }

    internal sealed class EnableIfDrawer : AttributeDrawer<EnableIfAttribute>
    {
        public override void Modify(EnableIfAttribute attribute, VisualElement container, DrawContext context)
        {
            var condition = context.Member.EnableCondition;

            if (condition is null) return;

            var memberElement = container.Q(context.Member.Name);

            // Read only members and broken buttons stay disabled
            if (!memberElement.enabledSelf) return;

            RuntimeBinding.Attach(container, Refresh, bindingName: "EnableIf");

            void Refresh()
            {
                var isEnabled = context.IsMetByAny(condition);

                memberElement.SetEnabled(isEnabled);
            }
        }
    }

    internal static class ConditionExtensions
    {
        /// <summary>With several objects selected one is enough, or members would disappear without a visible reason.</summary>
        public static bool IsMetByAny(this DrawContext context, MemberCondition condition)
        {
            return context.Owners.Any(condition.IsMet);
        }
    }
}
