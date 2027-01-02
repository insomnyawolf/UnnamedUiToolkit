using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;

namespace UnnamedUiToolkit
{
    /// <summary>
    /// Immutable description of a type, built once per domain.
    /// Nested types are looked up on demand, so types can reference themselves.
    /// </summary>
    internal sealed class TypeModel
    {
        private static readonly Dictionary<Type, TypeModel> Cache = new();
        private static readonly Dictionary<Type, bool> FeatureCache = new();

        public Type Type { get; }
        public IReadOnlyList<MemberModel> Members { get; }
        /// <summary>Attributes of the type that have a drawer.</summary>
        public IReadOnlyList<Attribute> Decorations { get; }
        public IReadOnlyList<TypeDrawer> Drawers { get; }
        public IReadOnlyList<MethodInfo> HierarchyCallbacks { get; }
        public IReadOnlyList<string> Errors { get; }

        private TypeModel(Type type)
        {
            Type = type;

            // Banners go on top wherever they are written, the rest keeps its order
            Decorations = type.GetCustomAttributes(true)
                .OfType<Attribute>()
                .Where(IsTypeDecoration)
                .OrderByDescending(attribute => attribute is BannerAttribute)
                .ToArray();

            Drawers = TypeDrawers.FindAll(type);

            var reader = new TypeReader(type);

            // OrderBy is stable, equal values keep the declaration order
            Members = reader.Members.OrderBy(member => member.Order).ToArray();
            HierarchyCallbacks = reader.HierarchyCallbacks;
            Errors = reader.Errors;
        }

        private static bool IsTypeDecoration(Attribute attribute)
        {
            var drawer = AttributeDrawers.Find(attribute);

            return drawer != null && !drawer.IsForMembersOnly;
        }

        public static TypeModel For(Type type)
        {
            if (!Cache.TryGetValue(type, out var model))
            {
                Cache[type] = model = new TypeModel(type);
            }

            return model;
        }

        public static bool IsRootTarget(Type type) => type.IsDefined(typeof(UnnamedUiToolkitAttribute), inherit: true);

        /// <summary>A user class or struct that can be drawn member by member.</summary>
        public static bool IsNestable(Type type)
        {
            if (type.IsPrimitive || type.IsEnum || type.IsArray || type.IsPointer || type.IsInterface || type.IsAbstract) return false;
            if (typeof(UnityEngine.Object).IsAssignableFrom(type)) return false;
            if (typeof(Delegate).IsAssignableFrom(type)) return false;
            if (typeof(IEnumerable).IsAssignableFrom(type)) return false;

            return !IsForeign(type);
        }

        /// <summary>True when the toolkit has something to add to the type, directly or in a nested one.</summary>
        public static bool HasFeatures(Type type)
        {
            if (!FeatureCache.TryGetValue(type, out var value))
            {
                FeatureCache[type] = value = Search(type, new HashSet<Type>());
            }

            return value;

            static bool Search(Type type, HashSet<Type> visited)
            {
                if (!IsNestable(type) || !visited.Add(type)) return false;
                if (IsRootTarget(type)) return true;

                var model = For(type);

                return model.HierarchyCallbacks.Count > 0
                    || model.Errors.Count > 0
                    || model.Decorations.Count > 0
                    || model.Drawers.Count > 0
                    || model.Members.Any(member => member.IsMarked || member.GetDecorations(usesPropertyField: true).Any() || (member.Button == null && Search(member.ValueType, visited)));
            }
        }

        /// <summary>From .NET or Unity, so it has nothing of ours to show.</summary>
        internal static bool IsForeign(Type type)
        {
            var space = type.Namespace;

            if (space is null) return false;

            return Is("System") || Is("UnityEngine") || Is("UnityEditor") || Is("Unity");

            bool Is(string root) => space == root || space.StartsWith(root + ".", StringComparison.Ordinal);
        }
    }
}
