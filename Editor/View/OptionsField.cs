using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;
using Object = UnityEngine.Object;

namespace UnnamedUiToolkit
{
    /// <summary>
    /// The dropdown of [Options]. Unity's own can't be used because its menu can't be replaced with a searchable one.
    /// </summary>
    internal sealed class OptionsField<T> : BaseField<T>
    {
        private const string NoValue = "None";
        private const string DifferentValues = "\u2014";

        private readonly bool IsSearchable;
        private readonly Button Input;
        private readonly TextElement ValueText = new();

        private List<T> Options = new();

        /// <summary>The objects had different values, and the user chose the one that the first object already has.</summary>
        public event Action<T> ChosenForAll;

        public OptionsField(string label, bool isSearchable) : this(label, isSearchable, new Button()) { }

        private OptionsField(string label, bool isSearchable, Button input) : base(label, input)
        {
            IsSearchable = isSearchable;
            Input = input;
            Input.clicked += Open;

            AddPopupLook();
            ShowValue();
        }

        public void SetOptions(List<T> options)
        {
            Options = options;
            ShowValue();
        }

        public override void SetValueWithoutNotify(T newValue)
        {
            base.SetValueWithoutNotify(newValue);
            ShowValue();
        }

        protected override void UpdateMixedValueContent() => ShowValue();

        private void AddPopupLook()
        {
            var arrow = new VisualElement { pickingMode = PickingMode.Ignore };

            AddToClassList(PopupField<T>.ussClassName);
            AddToClassList(BasePopupField<T, T>.ussClassName);

            Input.RemoveFromClassList(Button.ussClassName);
            Input.AddToClassList(BasePopupField<T, T>.inputUssClassName);
            Input.AddToClassList(PopupField<T>.inputUssClassName);

            ValueText.pickingMode = PickingMode.Ignore;
            ValueText.AddToClassList(BasePopupField<T, T>.textUssClassName);
            arrow.AddToClassList(BasePopupField<T, T>.arrowUssClassName);

            Input.Add(ValueText);
            Input.Add(arrow);
        }

        private void ShowValue()
        {
            // The base constructor calls this before the fields exist
            if (ValueText is null) return;

            var isMissing = HasValue(value) && !Options.Contains(value);
            var text = isMissing ? $"{TextOf(value)} (missing)" : TextOf(value);

            // With its event, Unity 2022 would save this text as the value
            INotifyValueChanged<string> shownText = ValueText;

            shownText.SetValueWithoutNotify(showMixedValue ? DifferentValues : text);
        }

        internal void Choose(T option)
        {
            var isSameValue = EqualityComparer<T>.Default.Equals(option, value);

            if (!isSameValue || !showMixedValue)
            {
                value = option;
                return;
            }

            // Unity 2022 neither reports nor saves a value that the first object already has
            ChosenForAll?.Invoke(option);
        }

        private static bool HasValue(T value)
        {
            // Deleted objects aren't really null
            if (value is Object unityObject) return unityObject != null;

            return value is string text ? text != "" : value is not null;
        }

        private static string TextOf(T value)
        {
            if (!HasValue(value)) return NoValue;

            return value is Object unityObject ? unityObject.name : value.ToString();
        }

        private void Open()
        {
            // It can be replaced while the menu is open
            var options = Options;

            if (IsSearchable && options.Count > 0)
            {
                var searchOptions = options.Select(option => new SearchOption(TextOf(option))).ToList();

                new SearchPopup(searchOptions, index => Choose(options[index])).Show(Input);
                return;
            }

            CreateMenu(options).DropDown(Input.worldBound);
        }

        private GenericMenu CreateMenu(List<T> options)
        {
            var menu = new GenericMenu();

            if (options.Count == 0)
            {
                menu.AddDisabledItem(new GUIContent("Nothing to choose"));
            }

            foreach (var option in options)
            {
                var isChosen = !showMixedValue && EqualityComparer<T>.Default.Equals(option, value);

                menu.AddItem(new GUIContent(TextOf(option)), isChosen, () => Choose(option));
            }

            return menu;
        }
    }
}
