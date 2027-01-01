using System;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace UnnamedUiToolkit
{
    /// <summary>
    /// A message that floats next to a field for a while, without moving anything around.
    /// Clicking on it closes it sooner.
    /// </summary>
    internal sealed class MessagePopover : HelpBox
    {
        private const long VisibleMilliseconds = 8000;
        private const long PlaceMilliseconds = 50;
        private const float Gap = 2;

        private readonly VisualElement Field;

        public MessagePopover(VisualElement field, string message, MessageLevel level) : base(message, IconFor(level))
        {
            Field = field;

            style.position = Position.Absolute;
            style.backgroundColor = BackgroundFor(level);
            style.marginLeft = 0;
            style.marginRight = 0;
            style.marginTop = 0;
            style.marginBottom = 0;

            RegisterCallback<ClickEvent>(_ => RemoveFromHierarchy());
            RegisterCallback<GeometryChangedEvent>(_ => Place());

            // The field can move without any event, for example when a foldout above it opens
            schedule.Execute(Place).Every(PlaceMilliseconds);
            schedule.Execute(RemoveFromHierarchy).StartingIn(VisibleMilliseconds);
        }

        public static HelpBoxMessageType IconFor(MessageLevel level) => level switch
        {
            MessageLevel.Info => HelpBoxMessageType.Info,
            MessageLevel.Warning => HelpBoxMessageType.Warning,
            MessageLevel.Error => HelpBoxMessageType.Error,
            _ => throw new ArgumentOutOfRangeException(nameof(level), level, "Unknown message level"),
        };

        // The one of HelpBox is see-through, the fields behind it would make it hard to read
        private static Color BackgroundFor(MessageLevel level)
        {
            var isDark = EditorGUIUtility.isProSkin;

            return level switch
            {
                MessageLevel.Info => isDark ? new Color32(0x2D, 0x37, 0x46, 0xFF) : new Color32(0xD9, 0xE5, 0xF5, 0xFF),
                MessageLevel.Warning => isDark ? new Color32(0x46, 0x40, 0x2A, 0xFF) : new Color32(0xF7, 0xEF, 0xCF, 0xFF),
                MessageLevel.Error => isDark ? new Color32(0x46, 0x2D, 0x2D, 0xFF) : new Color32(0xF5, 0xD9, 0xD9, 0xFF),
                _ => throw new ArgumentOutOfRangeException(nameof(level), level, "Unknown message level"),
            };
        }

        /// <summary>False inside a closed foldout, or while a condition hides it.</summary>
        public static bool CanShowOn(VisualElement field)
        {
            if (field?.panel is null) return false;

            for (var element = field; element != null; element = element.hierarchy.parent)
            {
                if (element.resolvedStyle.display == DisplayStyle.None) return false;
            }

            return true;
        }

        private void Place()
        {
            if (parent is null) return;

            if (!CanShowOn(Field))
            {
                RemoveFromHierarchy();
                return;
            }

            var fieldArea = parent.WorldToLocal(Field.worldBound);
            var height = layout.height;

            // It isn't known until the first layout, this runs again right after it
            if (float.IsNaN(height) || float.IsNaN(fieldArea.y)) return;

            style.left = fieldArea.xMin;
            style.width = fieldArea.width;
            style.top = FindTop(fieldArea, height);
        }

        /// <summary>Below the field, or above it when the inspector ends too soon.</summary>
        private float FindTop(Rect fieldArea, float height)
        {
            var below = fieldArea.yMax + Gap;
            var above = fieldArea.yMin - Gap - height;

            var fitsBelow = below + height <= parent.layout.height;
            var fitsAbove = above >= 0;

            return !fitsBelow && fitsAbove ? above : below;
        }
    }
}
