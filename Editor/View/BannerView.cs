using System;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace UnnamedUiToolkit
{
    /// <summary>The look of a [Banner] that has no drawer of its own.</summary>
    internal sealed class BannerView : VisualElement
    {
        private const float EdgeWidth = 4;
        private const float IconSize = 40;
        private const int TitleSize = 16;
        private const int TagSize = 11;

        // The tag is smaller than the title, this puts them at the same height
        private const float TagOffset = 3;
        private const float TagOpacity = 0.7f;

        private static readonly Color DefaultAccent = Color.gray;

        // Transparent, so they fit the theme
        private static readonly Color DarkThemeBackground = new(1, 1, 1, 0.08f);
        private static readonly Color LightThemeBackground = new(0, 0, 0, 0.1f);

        public BannerView(BannerAttribute banner)
        {
            var defaultBackground = EditorGUIUtility.isProSkin ? DarkThemeBackground : LightThemeBackground;

            style.flexDirection = FlexDirection.Row;
            style.alignItems = Align.Center;
            style.backgroundColor = ReadColor(banner.Background) ?? defaultBackground;
            style.borderLeftColor = ReadColor(banner.Accent) ?? DefaultAccent;
            style.borderLeftWidth = EdgeWidth;
            style.paddingTop = 6;
            style.paddingBottom = 6;
            style.paddingLeft = 8;
            style.paddingRight = 12;
            style.marginBottom = 6;

            if (!string.IsNullOrEmpty(banner.Icon))
            {
                Add(CreateIcon(banner.Icon));
            }

            Add(CreateTexts(banner));

            if (!string.IsNullOrEmpty(banner.Tag))
            {
                Add(CreateTag(banner));
            }
        }

        private static VisualElement CreateIcon(string pathOrGuid)
        {
            var pathOfGuid = AssetDatabase.GUIDToAssetPath(pathOrGuid);
            var path = string.IsNullOrEmpty(pathOfGuid) ? pathOrGuid : pathOfGuid;
            var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(path);

            if (texture == null) throw new FileNotFoundException($"There is no image at '{pathOrGuid}'.");

            var icon = new Image { name = "icon", image = texture, scaleMode = ScaleMode.ScaleToFit };

            icon.style.width = IconSize;
            icon.style.height = IconSize;
            icon.style.flexShrink = 0;
            icon.style.marginRight = 8;

            return icon;
        }

        private static VisualElement CreateTexts(BannerAttribute banner)
        {
            var texts = new VisualElement { name = "texts" };

            // Long texts wrap instead of making the band wider than the inspector
            texts.style.flexGrow = 1;
            texts.style.flexShrink = 1;
            texts.style.flexBasis = 0;

            var title = CreateLabel("title", banner.Title, banner.TitleColor);

            title.style.fontSize = TitleSize;
            title.style.unityFontStyleAndWeight = FontStyle.Bold;
            texts.Add(title);

            if (!string.IsNullOrEmpty(banner.Description))
            {
                texts.Add(CreateLabel("description", banner.Description, banner.DescriptionColor));
            }

            return texts;
        }

        private static Label CreateTag(BannerAttribute banner)
        {
            var tag = CreateLabel("tag", banner.Tag, banner.DescriptionColor);

            tag.style.fontSize = TagSize;
            tag.style.opacity = TagOpacity;
            tag.style.alignSelf = Align.FlexStart;
            tag.style.marginTop = TagOffset;
            tag.style.marginLeft = 8;

            // In a narrow inspector the title wraps, and the tag stays in one line
            tag.style.flexShrink = 0;
            tag.style.whiteSpace = WhiteSpace.NoWrap;

            return tag;
        }

        private static Label CreateLabel(string name, string text, string colorText)
        {
            var label = new Label(text) { name = name };
            var color = ReadColor(colorText);

            label.style.whiteSpace = WhiteSpace.Normal;

            if (color != null)
            {
                label.style.color = color.Value;
            }

            return label;
        }

        /// <summary>Null when there is no text, so the default is used.</summary>
        private static Color? ReadColor(string text)
        {
            if (text is null) return null;
            if (ColorUtility.TryParseHtmlString(text, out var color)) return color;

            // The view shows it in place of the banner
            throw new FormatException($"'{text}' isn't a color.");
        }
    }
}
