using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;

namespace UnnamedUiToolkit
{
    /// <summary>Where the values of an [Options] come from.</summary>
    public sealed class OptionsSource
    {
        private readonly MemberSource Source;

        public bool IsSearchable { get; }

        private OptionsSource(MemberSource source, bool isSearchable)
        {
            Source = source;
            IsSearchable = isSearchable;
        }

        /// <summary>With several objects, only the values that all of them have.</summary>
        internal List<T> Read<T>(IEnumerable<object> owners)
        {
            var valuesOfEach = owners.Select(ReadOne<T>).ToList();

            if (valuesOfEach.Count == 0) return new List<T>();

            return valuesOfEach.Aggregate((common, values) => common.Intersect(values)).Distinct().ToList();
        }

        private IEnumerable<T> ReadOne<T>(object owner)
        {
            var values = (IEnumerable)Source.Read(owner);

            return values is null ? Enumerable.Empty<T>() : values.Cast<T>();
        }

        /// <param name="error">Null when it can be used.</param>
        internal static OptionsSource Create(Type owner, OptionsAttribute attribute, Type valueType, out string error)
        {
            if (!IsSupported(valueType))
            {
                error = "it only works on string, int, float and Unity objects.";
                return null;
            }

            var source = MemberSource.Find(owner, attribute.MemberName, out error);

            if (source is null) return null;

            if (!HasValuesOf(source.ValueType, valueType))
            {
                error = $"'{attribute.MemberName}' has to be a list or an array of {valueType.Name}.";
                return null;
            }

            return new OptionsSource(source, attribute is SearchableOptionsAttribute);
        }

        private static bool IsSupported(Type type)
        {
            return type == typeof(string) || type == typeof(int) || type == typeof(float) || typeof(UnityEngine.Object).IsAssignableFrom(type);
        }

        private static bool HasValuesOf(Type listType, Type valueType)
        {
            return listType.GetInterfaces()
                .Append(listType)
                .Where(type => type.IsGenericType && type.GetGenericTypeDefinition() == typeof(IEnumerable<>))
                .Any(type => valueType.IsAssignableFrom(type.GetGenericArguments()[0]));
        }
    }
}
