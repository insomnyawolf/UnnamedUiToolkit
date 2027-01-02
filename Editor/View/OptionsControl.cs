using System;
using System.Linq;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine.UIElements;

namespace UnnamedUiToolkit
{
    /// <summary>Connects the dropdown of [Options] with its value and with the member that gives the options.</summary>
    internal static class OptionsControl
    {
        /// <param name="property">Null when the member isn't serialized.</param>
        /// <param name="save">Writes a value to every selected object, for when Unity doesn't do it.</param>
        public static VisualElement Create(DrawContext context, SerializedProperty property, Action<object> save)
        {
            var type = context.Member.ValueType;

            if (type == typeof(string)) return Create<string>(context, property, save);
            if (type == typeof(int)) return Create<int>(context, property, save);
            if (type == typeof(float)) return Create<float>(context, property, save);

            return Create<UnityEngine.Object>(context, property, save);
        }

        // SerializedProperty also knows it, but not when only the other selected objects change
        private static bool HasDifferentValues(DrawContext context)
        {
            return context.Owners.Select(context.Member.Get).Distinct().Count() > 1;
        }

        private static VisualElement Create<T>(DrawContext context, SerializedProperty property, Action<object> save)
        {
            var source = context.Member.Options;
            var field = new OptionsField<T>(context.Member.Label, source.IsSearchable);
            var errors = new MessageList();
            var container = new VisualElement();

            container.Add(field);
            container.Add(errors);
            field.ChosenForAll += value => save(value);

            LiveReading.Start(container, context, ReadOptions, ShowError);

            if (property != null)
            {
                field.AddToClassList(BaseField<T>.alignedFieldUssClassName);
                field.BindProperty(property);

                return container;
            }

            var control = RuntimeControls.Connect(field, save, value => value is T typedValue ? typedValue : default);

            RuntimeBinding.Attach(field, () => control.Show(context.Value));

            return container;

            void ReadOptions()
            {
                field.SetOptions(source.Read<T>(context.Owners));
                field.showMixedValue = HasDifferentValues(context);
                errors.Show(Array.Empty<InspectorMessage>());
            }

            void ShowError(string error)
            {
                errors.Show(new[] { new InspectorMessage($"The options failed: {error}", MessageLevel.Error) });
            }
        }
    }
}
