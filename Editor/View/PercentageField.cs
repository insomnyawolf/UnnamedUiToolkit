using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace UnnamedUiToolkit
{
    /// <summary>What every way of drawing [Percentage] shares.</summary>
    internal static class Percentages
    {
        public const string WrongType = "[Percentage] only works on float and double.";

        private const double OneHundredPercent = 100;

        // Dragging gives values like 1.3728, and nobody needs that much detail
        private const int ShownDecimals = 1;

        public static double ToShown(double value) => Math.Round(value * OneHundredPercent, ShownDecimals);

        public static double ToSaved(double number) => number / OneHundredPercent;
    }

    /// <summary>
    /// The slider and the number of [Percentage], for float and double.
    /// It is a single field, so Unity adds the prefab marks and the context menu on its own.
    /// </summary>
    internal sealed class PercentageField<T> : BaseField<T>
    {
        private const float NumberWidth = 50;

        private readonly PercentageAttribute Percentage;
        private readonly Slider Slider;

        // Delayed, or writing 150 would be limited to the minimum after the 1
        private readonly DoubleField Number = new() { isDelayed = true };

        public PercentageField(string label, PercentageAttribute percentage) : this(label, percentage, new VisualElement()) { }

        private PercentageField(string label, PercentageAttribute percentage, VisualElement input) : base(label, input)
        {
            Percentage = percentage;

            Slider = new Slider(percentage.Min, percentage.Max);
            Slider.style.flexGrow = 1;
            Slider.style.flexShrink = 1;
            Slider.style.marginLeft = 0;
            Slider.RegisterValueChangedCallback(change => value = FromNumber(change.newValue));

            Number.style.width = NumberWidth;
            Number.style.flexShrink = 0;
            Number.RegisterValueChangedCallback(change => ApplyNumber(change.newValue));

            // Unity 2022 would take the events of the inner controls for changes of this field
            input.RegisterCallback<ChangeEvent<float>>(change => change.StopPropagation());
            input.RegisterCallback<ChangeEvent<double>>(change => change.StopPropagation());

            input.style.flexDirection = FlexDirection.Row;
            input.Add(Slider);
            input.Add(Number);
            input.Add(CreateSign());

            ShowValue();
        }

        public override void SetValueWithoutNotify(T newValue)
        {
            base.SetValueWithoutNotify(newValue);
            ShowValue();
        }

        protected override void UpdateMixedValueContent() => ShowValue();

        private void ApplyNumber(double number)
        {
            value = FromNumber(Math.Clamp(Percentages.ToSaved(number), Percentage.Min, Percentage.Max));

            // Nothing else shows it when the limited value is the one it already had
            ShowValue();
        }

        private void ShowValue()
        {
            // The base constructor calls this before the controls exist
            if (Slider is null) return;

            var number = Convert.ToDouble(value);
            var shown = Percentages.ToShown(number);

            Slider.SetValueWithoutNotify((float)number);
            Slider.showMixedValue = showMixedValue;
            Number.showMixedValue = showMixedValue;

            // Setting the same number again would erase what the user is writing
            if (Number.value != shown)
            {
                Number.SetValueWithoutNotify(shown);
            }
        }

        private static T FromNumber(double number) => (T)Convert.ChangeType(number, typeof(T));

        private static Label CreateSign()
        {
            var sign = new Label("%");

            sign.style.flexShrink = 0;
            sign.style.unityTextAlign = TextAnchor.MiddleLeft;

            return sign;
        }
    }
}
