using System;
using System.Collections.Generic;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

namespace UnnamedUiToolkit
{
    /// <summary>Controls for values that Unity doesn't serialize. Serialized ones use PropertyField.</summary>
    internal static class RuntimeControls
    {
        internal readonly struct Control
        {
            public readonly VisualElement Element;
            public readonly Action<object> Show;

            public Control(VisualElement element, Action<object> show)
            {
                Element = element;
                Show = show;
            }
        }

        private static readonly Dictionary<Type, Func<string, Action<object>, Control>> Factories = new();

        static RuntimeControls()
        {
            Add<bool>(label => new Toggle(label));
            Add<int>(label => new IntegerField(label));
            Add<uint>(label => new UnsignedIntegerField(label));
            Add<long>(label => new LongField(label));
            Add<ulong>(label => new UnsignedLongField(label));
            Add<float>(label => new FloatField(label));
            Add<double>(label => new DoubleField(label));
            Add<string>(label => new TextField(label));
            Add<Vector2>(label => new Vector2Field(label));
            Add<Vector3>(label => new Vector3Field(label));
            Add<Vector4>(label => new Vector4Field(label));
            Add<Vector2Int>(label => new Vector2IntField(label));
            Add<Vector3Int>(label => new Vector3IntField(label));
            Add<Rect>(label => new RectField(label));
            Add<RectInt>(label => new RectIntField(label));
            Add<Bounds>(label => new BoundsField(label));
            Add<BoundsInt>(label => new BoundsIntField(label));
            Add<Color>(label => new ColorField(label));
            Add<Gradient>(label => new GradientField(label));
            Add<AnimationCurve>(label => new CurveField(label));
        }

        private static void Add<T>(Func<string, BaseField<T>> create) =>
            Factories[typeof(T)] = (label, edited) => Connect(create(label), edited, value => value is T typedValue ? typedValue : default);

        public static bool TryCreate(Type type, string label, Action<object> edited, out Control control)
        {
            if (Factories.TryGetValue(type, out var factory))
            {
                control = factory(label, edited);
                return true;
            }

            if (type.IsEnum)
            {
                var initial = (Enum)Enum.ToObject(type, 0);

                BaseField<Enum> field = type.IsDefined(typeof(FlagsAttribute), false)
                    ? new EnumFlagsField(label, initial)
                    : new EnumField(label, initial);

                control = Connect(field, edited, value => value as Enum ?? initial);
                return true;
            }

            if (typeof(UnityEngine.Object).IsAssignableFrom(type))
            {
                control = Connect(new ObjectField(label) { objectType = type }, edited, value => value as UnityEngine.Object);
                return true;
            }

            control = default;
            return false;
        }

        private static Control Connect<T>(BaseField<T> field, Action<object> edited, Func<object, T> convert)
        {
            field.AddToClassList(BaseField<T>.alignedFieldUssClassName);
            field.RegisterValueChangedCallback(changeEvent =>
            {
                // Composite fields contain other fields of possibly the same type
                if (changeEvent.target == field)
                {
                    edited(changeEvent.newValue);
                }
            });

            return new Control(field, value =>
            {
                var converted = convert(value);

                if (!EqualityComparer<T>.Default.Equals(field.value, converted))
                {
                    field.SetValueWithoutNotify(converted);
                }
            });
        }
    }
}
