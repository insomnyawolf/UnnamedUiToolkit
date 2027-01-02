using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

namespace UnnamedUiToolkit
{
    /// <summary>
    /// Only for lists and for inspectors without the toolkit. ToolkitView draws its own percentages.
    /// </summary>
    [CustomPropertyDrawer(typeof(PercentageAttribute))]
    internal sealed class PercentageDrawer : PropertyDrawer
    {
        private PercentageAttribute Percentage => (PercentageAttribute)attribute;

        public override VisualElement CreatePropertyGUI(SerializedProperty property)
        {
            return property.type switch
            {
                "float" => CreateField<float>(property),
                "double" => CreateField<double>(property),
                _ => new HelpBox(Percentages.WrongType, HelpBoxMessageType.Error),
            };
        }

        private VisualElement CreateField<T>(SerializedProperty property)
        {
            var field = new PercentageField<T>(preferredLabel, Percentage) { tooltip = property.tooltip };

            field.AddToClassList(BaseField<T>.alignedFieldUssClassName);
            field.BindProperty(property);

            return field;
        }

        /// <summary>For inspectors that don't use UI Toolkit.</summary>
        public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
        {
            // The property type of a double is also Float
            if (property.propertyType != SerializedPropertyType.Float)
            {
                EditorGUI.LabelField(position, label.text, Percentages.WrongType);
                return;
            }

            using var scope = new EditorGUI.PropertyScope(position, label, property);
            using var change = new EditorGUI.ChangeCheckScope();

            var labelWithSign = new GUIContent($"{label.text} (%)", label.tooltip);
            var shown = (float)Percentages.ToShown(property.doubleValue);
            var least = (float)Percentages.ToShown(Percentage.Min);
            var most = (float)Percentages.ToShown(Percentage.Max);
            var newShown = EditorGUI.Slider(position, labelWithSign, shown, least, most);

            if (change.changed)
            {
                property.doubleValue = Percentages.ToSaved(newShown);
            }
        }
    }
}
