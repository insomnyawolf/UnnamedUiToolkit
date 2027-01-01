using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace UnnamedUiToolkit
{
    /// <summary>The box of a [Group]. The members are added below its title.</summary>
    internal sealed class GroupView : VisualElement
    {
        private const string HelpIconName = "_Help";
        private const float HelpIconSize = 14;
        private const float EdgeWidth = 3;

        /// <summary>Foldouts and lists have their arrow to the left of the label.</summary>
        private const float FoldoutArrowSpace = 16;

        private static readonly Color DefaultAccent = Color.gray;

        // Transparent, so nested groups are visible too
        private static readonly Color DarkThemeBackground = new(1, 1, 1, 0.05f);
        private static readonly Color LightThemeBackground = new(0, 0, 0, 0.06f);

        public GroupView(GroupAttribute group)
        {
            style.backgroundColor = EditorGUIUtility.isProSkin ? DarkThemeBackground : LightThemeBackground;
            style.borderLeftWidth = EdgeWidth;
            style.borderLeftColor = GetAccent(group);
            style.marginTop = 4;
            style.marginBottom = 4;
            style.paddingTop = 4;
            style.paddingBottom = 4;
            style.paddingLeft = FoldoutArrowSpace;
            style.paddingRight = 4;

            Add(CreateTitle(group));
        }

        public static bool IsAccentValid(GroupAttribute group)
        {
            return group.Accent is null || ColorUtility.TryParseHtmlString(group.Accent, out _);
        }

        private static Color GetAccent(GroupAttribute group)
        {
            return ColorUtility.TryParseHtmlString(group.Accent, out var accent) ? accent : DefaultAccent;
        }

        private static VisualElement CreateTitle(GroupAttribute group)
        {
            var row = new VisualElement { tooltip = group.Tooltip };
            var title = new Label(group.Title);

            title.style.unityFontStyleAndWeight = FontStyle.Bold;
            title.style.marginLeft = 4;

            row.style.flexDirection = FlexDirection.Row;
            row.style.alignItems = Align.Center;
            row.style.alignSelf = Align.FlexStart;
            row.style.marginBottom = 2;
            row.Add(title);

            if (!string.IsNullOrEmpty(group.Tooltip))
            {
                row.Add(CreateHelpIcon());
            }

            return row;
        }

        /// <summary>Without it nobody would know that there is a tooltip.</summary>
        private static VisualElement CreateHelpIcon()
        {
            var icon = new Image { image = EditorGUIUtility.IconContent(HelpIconName).image };

            icon.style.width = HelpIconSize;
            icon.style.height = HelpIconSize;
            icon.style.marginLeft = 4;

            return icon;
        }
    }
}
