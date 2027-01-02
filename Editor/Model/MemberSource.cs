using System;
using System.Reflection;

namespace UnnamedUiToolkit
{
    /// <summary>A field, a property or a method without parameters that an attribute names.</summary>
    internal sealed class MemberSource
    {
        private const BindingFlags Flags = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;

        private readonly MemberInfo Member;

        private MemberSource(MemberInfo member) => Member = member;

        public Type ValueType => Member switch
        {
            FieldInfo field => field.FieldType,
            PropertyInfo property => property.PropertyType,
            MethodInfo method => method.ReturnType,
            _ => typeof(void),
        };

        public object Read(object owner) => Member switch
        {
            FieldInfo field => field.GetValue(owner),
            PropertyInfo property => property.GetValue(owner),
            MethodInfo method => method.Invoke(owner, null),
            _ => null,
        };

        /// <param name="error">Null when it was found.</param>
        public static MemberSource Find(Type owner, string name, out string error)
        {
            error = null;

            // Private members of base types are only visible from the type that declares them
            for (var type = owner; type != null; type = type.BaseType)
            {
                var field = type.GetField(name, Flags);

                if (field != null) return new MemberSource(field);

                var property = type.GetProperty(name, Flags);

                if (property != null && property.CanRead) return new MemberSource(property);

                var method = type.GetMethod(name, Flags, null, Type.EmptyTypes, null);

                if (method != null && !method.ContainsGenericParameters) return new MemberSource(method);
            }

            error = $"'{owner.Name}' doesn't have a field, property or method without parameters called '{name}'.";

            return null;
        }
    }
}
