using System;
using System.Reflection;
using System.Runtime.ExceptionServices;

namespace UnnamedUiToolkit
{
    /// <summary>A user method and how to fill its parameters.</summary>
    public sealed class Callback
    {
        private const BindingFlags Flags = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;

        private readonly MethodInfo Method;
        private readonly Func<MemberChange, object[]> Arguments;

        public string Name => Method.Name;

        private Callback(MethodInfo method, Func<MemberChange, object[]> arguments)
        {
            Method = method;
            Arguments = arguments;
        }

        public void Invoke(object owner, MemberChange change) => Call(Method, owner, Arguments(change));

        internal static void Call(MethodInfo method, object owner, params object[] arguments)
        {
            try
            {
                method.Invoke(method.IsStatic ? null : owner, arguments);
            }
            catch (TargetInvocationException e) when (e.InnerException != null)
            {
                ExceptionDispatchInfo.Capture(e.InnerException).Throw();
            }
        }

        /// <summary>Finds the overload that takes the most information.</summary>
        internal static Callback Find(Type owner, string name, Type valueType, out string error)
        {
            error = null;
            Callback best = null;
            var bestScore = -1;
            var found = false;

            for (var type = owner; type != null && bestScore < 0; type = type.BaseType)
            {
                foreach (var method in type.GetMethods(Flags))
                {
                    if (method.Name != name || method.ContainsGenericParameters) continue;

                    found = true;

                    var (score, arguments) = Match(method.GetParameters(), valueType);

                    if (score <= bestScore) continue;

                    bestScore = score;
                    best = new Callback(method, arguments);
                }
            }

            if (best != null) return best;

            error = found
                ? $"'{owner.Name}.{name}' must take (), ({valueType.Name}), ({valueType.Name}, {valueType.Name}) or (MemberChange)."
                : $"Method '{name}' doesn't exist on '{owner.Name}'.";

            return null;
        }

        private static (int, Func<MemberChange, object[]>) Match(ParameterInfo[] parameters, Type valueType)
        {
            bool Accepts(int i) => parameters[i].ParameterType.IsAssignableFrom(valueType);

            if (parameters.Length == 0) return (0, _ => Array.Empty<object>());
            if (parameters.Length == 1 && parameters[0].ParameterType == typeof(MemberChange)) return (3, change => new object[] { change });
            if (parameters.Length == 1 && Accepts(0)) return (1, change => new[] { change.NewValue });
            if (parameters.Length == 2 && Accepts(0) && Accepts(1)) return (2, change => new[] { change.OldValue, change.NewValue });

            return (-1, null);
        }
    }
}
