using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace UnnamedUiToolkit
{
    /// <summary>
    /// A list with a search field, to choose one of many options. Use it in your own drawers.
    /// </summary>
    public sealed class SearchPopup : PopupWindowContent
    {
        // Unity's AdvancedDropdown isn't used because all its text turns red
        // when a UI Toolkit button is the first one to open it

        private const float LeastWidth = 250;
        private const float MostHeight = 320;

        private readonly SearchView View;
        private readonly Action<int> Chosen;

        private float Width = LeastWidth;

        /// <param name="chosen">Gets the position in the options. Not called when it is closed without choosing.</param>
        public SearchPopup(List<SearchOption> options, Action<int> chosen)
        {
            Chosen = chosen;
            View = new SearchView(options);
            View.Chosen += CloseAndChoose;
            View.Cancelled += () => editorWindow.Close();
        }

        /// <summary>Opens it below the button, and at least as wide.</summary>
        public void Show(VisualElement button)
        {
            Width = Mathf.Max(LeastWidth, button.worldBound.width);

            UnityEditor.PopupWindow.Show(button.worldBound, this);
        }

        public override Vector2 GetWindowSize() => new(Width, Mathf.Min(View.FullHeight, MostHeight));

        // Unity 2022 requires it, the content is added in OnOpen
        public override void OnGUI(Rect rect) { }

        public override void OnOpen() => editorWindow.rootVisualElement.Add(View);

        private void CloseAndChoose(int index)
        {
            editorWindow.Close();
            Chosen(index);
        }
    }

    public sealed class SearchOption
    {
        public string Text { get; }
        /// <summary>Shown at the right, for example what it belongs to. The search also finds it.</summary>
        public string Detail { get; }
        /// <summary>Shown in another color. It isn't moved, so put it first in the list.</summary>
        public bool IsSuggested { get; }

        public SearchOption(string text, string detail = "", bool isSuggested = false)
        {
            Text = text;
            Detail = detail;
            IsSuggested = isSuggested;
        }

        internal bool Contains(string searched)
        {
            return Text.Contains(searched, StringComparison.OrdinalIgnoreCase)
                || Detail.Contains(searched, StringComparison.OrdinalIgnoreCase);
        }
    }
}
