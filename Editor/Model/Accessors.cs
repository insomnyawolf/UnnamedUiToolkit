using System;
using System.Linq.Expressions;
using System.Reflection;

namespace UnnamedUiToolkit
{
    /// <summary>Compiled getters and setters. Setters also work on boxed structs.</summary>
    internal static class Accessors
    {
        public static Func<object, object> Getter(MemberInfo member)
        {
            var owner = Expression.Parameter(typeof(object), "owner");
            var body = Expression.Convert(Access(owner, member), typeof(object));

            return Expression.Lambda<Func<object, object>>(body, owner).Compile();
        }

        public static Action<object, object> Setter(MemberInfo member, Type valueType)
        {
            var owner = Expression.Parameter(typeof(object), "owner");
            var value = Expression.Parameter(typeof(object), "value");
            var body = Expression.Assign(Access(owner, member), Expression.Convert(value, valueType));

            return Expression.Lambda<Action<object, object>>(body, owner, value).Compile();
        }

        private static MemberExpression Access(Expression owner, MemberInfo member)
        {
            var type = member.DeclaringType;

            // Unbox points inside the box, Convert would write to a copy
            var instance = type.IsValueType ? Expression.Unbox(owner, type) : Expression.Convert(owner, type);

            return Expression.MakeMemberAccess(instance, member);
        }
    }
}
