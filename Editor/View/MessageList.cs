using System.Collections.Generic;
using System.Linq;
using UnityEngine.UIElements;

namespace UnnamedUiToolkit
{
    /// <summary>
    /// Shows messages, one box for each. Use it in your own drawers when the texts come from
    /// editor code, which [LiveMessage] can't reach.
    /// </summary>
    public sealed class MessageList : VisualElement
    {
        private List<InspectorMessage> ShownMessages = new();

        /// <summary>Replaces what it shows. Cheap when nothing changed, so it can be called often.</summary>
        public void Show(IEnumerable<InspectorMessage> messages)
        {
            var newMessages = messages.Where(message => !string.IsNullOrEmpty(message.Text)).ToList();

            if (newMessages.SequenceEqual(ShownMessages)) return;

            ShownMessages = newMessages;
            Clear();

            foreach (var message in newMessages)
            {
                Add(new HelpBox(message.Text, MessagePopover.IconFor(message.Level)));
            }
        }
    }
}
