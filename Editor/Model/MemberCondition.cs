using System;
using System.Reflection;

namespace UnnamedUiToolkit
{
    /// <summary>Checks if another member of the same object has a value.</summary>
    public sealed class MemberCondition
    {
        private const BindingFlags Flags = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;

        private readonly MemberInfo Source;
        private readonly object ExpectedValue;

        private MemberCondition(MemberInfo source, object expectedValue)
        {
            Source = source;
            ExpectedValue = expectedValue;
        }

        public bool IsMet(object owner)
        {
            var currentValue = ReadValue(owner);

            return Equals(currentValue, ExpectedValue);
        }

        private object ReadValue(object owner)
        {
            return Source switch
            {
                FieldInfo field => field.GetValue(owner),
                PropertyInfo property => property.GetValue(owner),
                MethodInfo method => method.Invoke(owner, null),
                _ => null,
            };
        }

        internal static MemberCondition Create(Type owner, ConditionAttribute attribute, out string error)
        {
            var source = FindSource(owner, attribute.MemberName);

            if (source is null)
            {
                error = $"'{owner.Name}' doesn't have a field, property or method without parameters called '{attribute.MemberName}'.";
                return null;
            }

            var sourceType = GetValueType(source);
            var requestedValue = attribute.ExpectedValue ?? true;

            if (!TryConvert(requestedValue, sourceType, out var expectedValue))
            {
                error = $"'{attribute.MemberName}' is a {sourceType.Name}, so it can't be compared with '{requestedValue}'.";
                return null;
            }

            error = null;

            return new MemberCondition(source, expectedValue);
        }

        private static MemberInfo FindSource(Type owner, string name)
        {
            // Private members of base types are only visible from the type that declares them
            for (var type = owner; type != null; type = type.BaseType)
            {
                var field = type.GetField(name, Flags);

                if (field != null) return field;

                var property = type.GetProperty(name, Flags);

                if (property != null && property.CanRead) return property;

                var method = type.GetMethod(name, Flags, null, Type.EmptyTypes, null);

                if (method != null && !method.ContainsGenericParameters) return method;
            }

            return null;
        }

        private static Type GetValueType(MemberInfo source)
        {
            return source switch
            {
                FieldInfo field => field.FieldType,
                PropertyInfo property => property.PropertyType,
                MethodInfo method => method.ReturnType,
                _ => typeof(void),
            };
        }

        /// <summary>Allows writing 1 for a float, but not mixing unrelated types.</summary>
        private static bool TryConvert(object value, Type targetType, out object converted)
        {
            converted = value;

            if (targetType.IsInstanceOfType(value)) return true;

            if (!IsNumber(value.GetType()) || !IsNumber(targetType)) return false;

            try
            {
                converted = Convert.ChangeType(value, targetType);
                return true;
            }
            catch (OverflowException)
            {
                return false;
            }
        }

        private static bool IsNumber(Type type)
        {
            return type.IsPrimitive && type != typeof(bool) && type != typeof(char);
        }
    }
}
