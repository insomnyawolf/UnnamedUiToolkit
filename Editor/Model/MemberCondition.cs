using System;

namespace UnnamedUiToolkit
{
    /// <summary>Checks if another member of the same object has a value.</summary>
    public sealed class MemberCondition
    {
        private readonly MemberSource Source;
        private readonly object ExpectedValue;

        private MemberCondition(MemberSource source, object expectedValue)
        {
            Source = source;
            ExpectedValue = expectedValue;
        }

        public bool IsMet(object owner)
        {
            var currentValue = Source.Read(owner);

            return Equals(currentValue, ExpectedValue);
        }

        internal static MemberCondition Create(Type owner, ConditionAttribute attribute, out string error)
        {
            var source = MemberSource.Find(owner, attribute.MemberName, out error);

            if (source is null) return null;

            var sourceType = source.ValueType;
            var requestedValue = attribute.ExpectedValue ?? true;

            if (!TryConvert(requestedValue, sourceType, out var expectedValue))
            {
                error = $"'{attribute.MemberName}' is a {sourceType.Name}, so it can't be compared with '{requestedValue}'.";
                return null;
            }

            error = null;

            return new MemberCondition(source, expectedValue);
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
