using UnityEngine.UIElements;

namespace UnnamedUiToolkit
{
    internal sealed class OnChangeDelayedDrawer : AttributeDrawer<OnChangeDelayedAttribute>
    {
        public override void Modify(OnChangeDelayedAttribute attribute, VisualElement container, DrawContext context)
        {
            // PropertyField creates its controls later, and again each time it is bound.
            // They always exist by the time the user can type in them.
            container.RegisterCallback<FocusInEvent>(_ => DelayTextInputs(container), TrickleDown.TrickleDown);
        }

        private static void DelayTextInputs(VisualElement container)
        {
            var textElements = container.Query<TextElement>().ToList();

            foreach (var textElement in textElements)
            {
                ITextEdition textEdition = textElement;

                textEdition.isDelayed = true;
            }
        }
    }
}
