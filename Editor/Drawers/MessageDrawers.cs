using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine.UIElements;

namespace UnnamedUiToolkit
{
    internal sealed class MessageDrawer : AttributeDrawer<MessageAttribute>
    {
        public override VisualElement Before(MessageAttribute message, DrawContext context)
        {
            return new HelpBox(message.Text, MessagePopover.IconFor(message.Level));
        }
    }

    internal sealed class LiveMessageDrawer : AttributeDrawer<LiveMessageAttribute>
    {
        public override VisualElement Before(LiveMessageAttribute attribute, DrawContext context)
        {
            // The view shows what is thrown here in place of the message
            var source = FindSource(attribute, context.DeclaringType);
            var list = new MessageList();

            LiveReading.Start(list, context,
                read: () => list.Show(ReadMessages(source, attribute.Level, context)),
                showError: error => list.Show(new[] { new InspectorMessage($"'{attribute.MemberName}' failed: {error}", MessageLevel.Error) }));

            return list;
        }

        private static MemberSource FindSource(LiveMessageAttribute attribute, Type type)
        {
            var source = MemberSource.Find(type, attribute.MemberName, out var error);

            if (error != null) throw new ArgumentException(error);

            var valueType = Nullable.GetUnderlyingType(source.ValueType) ?? source.ValueType;
            var isSupported = valueType == typeof(string)
                || valueType == typeof(InspectorMessage)
                || typeof(IEnumerable<InspectorMessage>).IsAssignableFrom(valueType);

            if (!isSupported)
            {
                throw new ArgumentException($"'{attribute.MemberName}' is a {valueType.Name}, it has to be a string, an InspectorMessage or several of them.");
            }

            return source;
        }

        /// <summary>From every selected object, without repeating the ones that are the same.</summary>
        private static List<InspectorMessage> ReadMessages(MemberSource source, MessageLevel level, DrawContext context)
        {
            return context.DeclaringObjects
                .SelectMany(owner => ToMessages(source.Read(owner), level))
                .Distinct()
                .ToList();
        }

        private static IEnumerable<InspectorMessage> ToMessages(object value, MessageLevel level) => value switch
        {
            string text => new[] { new InspectorMessage(text, level) },
            InspectorMessage message => new[] { message },
            IEnumerable<InspectorMessage> messages => messages,
            _ => Array.Empty<InspectorMessage>(),
        };
    }
}
