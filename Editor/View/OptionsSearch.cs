using System;
using System.Collections.Generic;
using UnityEditor.IMGUI.Controls;
using UnityEngine;

namespace UnnamedUiToolkit
{
    /// <summary>The list with a search field, the same that Unity has in Add Component.</summary>
    internal sealed class OptionsSearch : AdvancedDropdown
    {
        private const float LeastHeight = 250;

        private readonly string Title;
        private readonly List<string> Texts;
        private readonly Action<int> Chosen;

        /// <param name="chosen">Gets the position in the texts.</param>
        public OptionsSearch(string title, List<string> texts, Action<int> chosen) : base(new AdvancedDropdownState())
        {
            Title = title;
            Texts = texts;
            Chosen = chosen;
            minimumSize = new Vector2(0, LeastHeight);
        }

        protected override AdvancedDropdownItem BuildRoot()
        {
            var root = new AdvancedDropdownItem(Title);

            for (var index = 0; index < Texts.Count; index++)
            {
                root.AddChild(new AdvancedDropdownItem(Texts[index]) { id = index });
            }

            return root;
        }

        protected override void ItemSelected(AdvancedDropdownItem item) => Chosen(item.id);
    }
}
