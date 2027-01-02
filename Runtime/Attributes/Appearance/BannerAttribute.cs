using System;
using System.Runtime.CompilerServices;

namespace UnnamedUiToolkit
{
    /// <summary>
    /// A band with a title on top of the inspector, as wide as the window.
    /// Inherit from it to reuse a style. For another design, also inherit from BannerDrawer.
    /// Colors are written like "#59C08A", and the ones that are missing follow the theme.
    /// </summary>
    [AttributeUsage(AttributeTargets.Class, Inherited = true)]
    public class BannerAttribute : UnnamedUiToolkitAttribute
    {
        public string Title { get; }
        public string Description { get; set; }
        /// <summary>A small text at the right, for example the name of the package it belongs to.</summary>
        public string Tag { get; set; }

        /// <summary>The path of an image, or its guid if the folder can be moved.</summary>
        public string Icon { get; set; }

        public string Background { get; set; }
        /// <summary>Color of the left edge.</summary>
        public string Accent { get; set; }
        public string TitleColor { get; set; }
        /// <summary>Also the color of the tag.</summary>
        public string DescriptionColor { get; set; }

        public BannerAttribute(string title, [CallerLineNumber] int line = 0) : base(line) => Title = title;
    }
}
