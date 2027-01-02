using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

namespace UnnamedUiToolkit
{
    /// <summary>What a SearchPopup shows. It works without the mouse, the focus stays in the search field.</summary>
    internal sealed class SearchView : VisualElement
    {
        private const float RowHeight = 20;
        private const float SearchHeight = 30;
        private const float Spacing = 6;
        private const float DetailOpacity = 0.6f;

        private readonly List<SearchOption> Options;
        private readonly ToolbarSearchField SearchField = new();
        private readonly ListView List = new();

        private List<SearchOption> ShownOptions;

        // The one of the list isn't reliable until it has been drawn
        private int SelectedIndex;

        /// <summary>Gives the position in the options.</summary>
        public event Action<int> Chosen;
        public event Action Cancelled;

        /// <summary>What it needs to show all the options at once.</summary>
        public float FullHeight => SearchHeight + Options.Count * RowHeight;

        public SearchView(List<SearchOption> options)
        {
            Options = options;
            ShownOptions = options;
            style.flexGrow = 1;

            SetUpSearchField();
            SetUpList();
            Add(SearchField);
            Add(List);
            RegisterCallback<KeyDownEvent>(HandleKey, TrickleDown.TrickleDown);

            // Neither of them works before it is in a window
            schedule.Execute(() =>
            {
                SearchField.Focus();
                Select(SelectedIndex);
            });
        }

        private void SetUpSearchField()
        {
            SearchField.style.width = StyleKeyword.Auto;
            SearchField.style.marginTop = Spacing;
            SearchField.RegisterValueChangedCallback(change => Filter(change.newValue));
        }

        private void SetUpList()
        {
            // The arrow keys would move the focus away from the search field
            List.focusable = false;
            List.Q<ScrollView>().focusable = false;

            List.style.flexGrow = 1;
            List.fixedItemHeight = RowHeight;
            List.makeItem = CreateRow;
            List.bindItem = (row, index) => ShowOption(row, ShownOptions[index]);
            List.itemsSource = ShownOptions;
        }

        private void Filter(string searched)
        {
            var words = searched.Split(' ', StringSplitOptions.RemoveEmptyEntries);

            ShownOptions = Options.Where(option => words.All(option.Contains)).ToList();
            List.itemsSource = ShownOptions;
            List.Rebuild();
            Select(0);
        }

        private void Select(int index)
        {
            if (ShownOptions.Count == 0) return;

            SelectedIndex = Mathf.Clamp(index, 0, ShownOptions.Count - 1);
            List.SetSelection(SelectedIndex);
            List.ScrollToItem(SelectedIndex);
        }

        private void HandleKey(KeyDownEvent key)
        {
            switch (key.keyCode)
            {
                case KeyCode.DownArrow:
                    Select(SelectedIndex + 1);
                    break;

                case KeyCode.UpArrow:
                    Select(SelectedIndex - 1);
                    break;

                case KeyCode.Return:
                case KeyCode.KeypadEnter:
                    ChooseSelected();
                    break;

                case KeyCode.Escape:
                    Cancelled?.Invoke();
                    break;

                // The search field needs all the other ones
                default:
                    return;
            }

            key.StopPropagation();
        }

        private void ChooseSelected()
        {
            if (ShownOptions.Count == 0) return;

            Choose(Options.IndexOf(ShownOptions[SelectedIndex]));
        }

        internal void Choose(int index) => Chosen?.Invoke(index);

        private VisualElement CreateRow()
        {
            var row = new VisualElement();
            var text = new Label();
            var detail = new Label();

            row.style.flexDirection = FlexDirection.Row;
            row.style.alignItems = Align.Center;
            row.style.paddingLeft = Spacing;
            row.style.paddingRight = Spacing;

            text.style.flexGrow = 1;
            text.style.flexShrink = 1;
            text.style.overflow = Overflow.Hidden;
            text.style.textOverflow = TextOverflow.Ellipsis;
            detail.style.opacity = DetailOpacity;

            row.Add(text);
            row.Add(detail);
            row.RegisterCallback<ClickEvent>(_ => Choose(Options.IndexOf((SearchOption)row.userData)));

            return row;
        }

        private static void ShowOption(VisualElement row, SearchOption option)
        {
            var text = (Label)row[0];
            var detail = (Label)row[1];

            row.userData = option;
            row.tooltip = option.Detail == "" ? option.Text : $"{option.Text}\n{option.Detail}";
            text.text = option.Text;
            detail.text = option.Detail;

            // The rows are reused, so the other ones have to lose the color
            text.style.color = option.IsSuggested ? SuggestedColor : StyleKeyword.Null;
            text.style.unityFontStyleAndWeight = option.IsSuggested ? FontStyle.Bold : FontStyle.Normal;
        }

        // The background is dark or light depending on the theme
        private static Color SuggestedColor => EditorGUIUtility.isProSkin
            ? new Color32(0x59, 0xC0, 0x8A, 0xFF)
            : new Color32(0x1B, 0x6B, 0x41, 0xFF);
    }
}
