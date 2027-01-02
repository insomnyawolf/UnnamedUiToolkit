using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEngine;

namespace UnnamedUiToolkit
{
    /// <summary>Finds the members of a type that can be shown, in the order they are written.</summary>
    internal sealed class TypeReader
    {
        private const BindingFlags Flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;

        private readonly Type Type;

        // Overrides are listed again by each derived type
        private readonly HashSet<MethodInfo> KnownMethods = new();

        public List<MemberModel> Members { get; } = new();
        public List<MethodInfo> HierarchyCallbacks { get; } = new();
        public List<string> Errors { get; } = new();

        public TypeReader(Type type)
        {
            Type = type;

            foreach (var level in Levels(type))
            {
                ReadLevel(level);
            }
        }

        /// <summary>The type and the ones it inherits from, base types first.</summary>
        private static IEnumerable<Type> Levels(Type type)
        {
            var levels = new Stack<Type>();

            for (var current = type; current != null && !TypeModel.IsForeign(current); current = current.BaseType)
            {
                levels.Push(current);
            }

            return levels;
        }

        private void ReadLevel(Type level)
        {
            var autoProperties = new HashSet<PropertyInfo>();
            var members = ReadFields(level, autoProperties);
            var properties = ReadProperties(level, autoProperties);
            var buttons = ReadMethods(level);

            foreach (var member in properties.Concat(buttons).OrderBy(member => member.AccessorToken))
            {
                Insert(members, member);
            }

            Members.AddRange(members);
        }

        /// <param name="autoProperties">Gets the properties that were read through their field.</param>
        private List<MemberModel> ReadFields(Type level, HashSet<PropertyInfo> autoProperties)
        {
            var members = new List<MemberModel>();

            foreach (var field in level.GetFields(Flags).OrderBy(field => field.MetadataToken))
            {
                var property = GetAutoProperty(field);

                if (property != null)
                {
                    autoProperties.Add(property);
                }

                var attributes = ReadAttributes(field, property);
                var isSerialized = IsSerialized(field);

                var isMarked = attributes.Count > 0 || HasPercentage(field) || (property != null && HasPercentage(property));

                if (IsSkipped(attributes) || (!isSerialized && !isMarked)) continue;

                var member = new MemberModel(field, field.IsInitOnly ? null : field, field.FieldType)
                {
                    Name = property?.Name ?? field.Name,
                    SerializedName = isSerialized ? field.Name : null,
                    IsManagedReference = field.IsDefined(typeof(SerializeReference)),
                    IsHidden = field.IsDefined(typeof(HideInInspector)),
                    AccessorToken = property?.GetGetMethod(true)?.MetadataToken ?? 0,
                    FieldAttributes = Attribute.GetCustomAttributes(field),
                    OtherAttributes = property is null ? Array.Empty<Attribute>() : Attribute.GetCustomAttributes(property),
                };

                MemberSetup.Apply(Type, member, attributes);
                members.Add(member);
            }

            return members;
        }

        private List<MemberModel> ReadProperties(Type level, HashSet<PropertyInfo> autoProperties)
        {
            var members = new List<MemberModel>();

            foreach (var property in level.GetProperties(Flags).OrderBy(property => property.MetadataToken))
            {
                if (autoProperties.Contains(property)) continue;

                var attributes = ReadAttributes(property, null);

                var isMarked = attributes.Count > 0 || HasPercentage(property);

                if (!isMarked || IsSkipped(attributes)) continue;

                var getter = property.GetGetMethod(true);

                if (getter is null || property.GetIndexParameters().Length > 0)
                {
                    Errors.Add($"'{level.Name}.{property.Name}' can't be shown: it needs a getter without parameters.");
                    continue;
                }

                if (!KnownMethods.Add(getter.GetBaseDefinition())) continue;

                var member = new MemberModel(property, property.GetSetMethod(true) is null ? null : property, property.PropertyType)
                {
                    Name = property.Name,
                    AccessorToken = getter.MetadataToken,
                    OtherAttributes = Attribute.GetCustomAttributes(property),
                };

                MemberSetup.Apply(Type, member, attributes);
                members.Add(member);
            }

            return members;
        }

        /// <summary>Returns the buttons, and keeps the hierarchy callbacks it finds.</summary>
        private List<MemberModel> ReadMethods(Type level)
        {
            var buttons = new List<MemberModel>();

            foreach (var method in level.GetMethods(Flags).OrderBy(method => method.MetadataToken))
            {
                var attributes = ReadAttributes(method, null);

                if (attributes.Count == 0 || IsSkipped(attributes)) continue;
                if (!KnownMethods.Add(method.GetBaseDefinition())) continue;

                if (attributes.Any(attribute => attribute is OnHierarchyChangeAttribute))
                {
                    AddHierarchyCallback(level, method);
                }

                if (attributes.Any(attribute => attribute is ButtonAttribute))
                {
                    buttons.Add(CreateButton(level, method, attributes));
                }
            }

            return buttons;
        }

        private void AddHierarchyCallback(Type level, MethodInfo method)
        {
            var parameters = method.GetParameters();
            var takesNothing = parameters.Length == 0;
            var takesChange = parameters.Length == 1 && parameters[0].ParameterType == typeof(HierarchyChange);

            if (method.ContainsGenericParameters || (!takesNothing && !takesChange))
            {
                Errors.Add($"[OnHierarchyChange] '{level.Name}.{method.Name}' must take () or (HierarchyChange).");
                return;
            }

            HierarchyCallbacks.Add(method);
        }

        private MemberModel CreateButton(Type level, MethodInfo method, List<UnnamedUiToolkitAttribute> attributes)
        {
            var button = new MemberModel(null, null, typeof(void))
            {
                Name = method.Name,
                Button = method,
                AccessorToken = method.MetadataToken,
                OtherAttributes = Attribute.GetCustomAttributes(method),
            };

            MemberSetup.Apply(Type, button, attributes);

            if (method.GetParameters().Length > 0 || method.ContainsGenericParameters)
            {
                button.Errors.Add($"[Button] '{level.Name}.{method.Name}' can't have parameters.");
            }

            return button;
        }

        /// <summary>
        /// Metadata keeps the order of fields and of methods, but not between them.
        /// Annotated members know their line and auto properties have both, so they are used as anchors.
        /// </summary>
        private static void Insert(List<MemberModel> members, MemberModel member)
        {
            // End of the type unless an anchor says otherwise
            var index = members.Count;

            for (var i = members.Count - 1; i >= 0; i--)
            {
                var isAfter = IsAfter(member, members[i]);

                if (isAfter is null) continue;

                index = isAfter.Value ? i + 1 : i;

                if (isAfter.Value) break;
            }

            members.Insert(index, member);
        }

        /// <summary>Null when nothing tells which one was written first.</summary>
        private static bool? IsAfter(MemberModel member, MemberModel other)
        {
            if (other.Line > 0 && member.Line > 0) return other.Line <= member.Line;
            if (other.AccessorToken > 0) return other.AccessorToken < member.AccessorToken;

            return null;
        }

        // [Percentage] can't be one of our attributes, Unity only accepts its own base class
        private static bool HasPercentage(MemberInfo member) => Attribute.IsDefined(member, typeof(PercentageAttribute));

        private static bool IsSkipped(List<UnnamedUiToolkitAttribute> attributes) => attributes.Any(attribute => attribute is SkipAttribute);

        private static List<UnnamedUiToolkitAttribute> ReadAttributes(MemberInfo member, MemberInfo second)
        {
            var attributes = Attribute.GetCustomAttributes(member, typeof(UnnamedUiToolkitAttribute), true).Cast<UnnamedUiToolkitAttribute>().ToList();

            if (second != null)
            {
                attributes.AddRange(ReadAttributes(second, null));
            }

            return attributes;
        }

        private static PropertyInfo GetAutoProperty(FieldInfo field)
        {
            const string suffix = ">k__BackingField";

            if (!field.Name.StartsWith("<") || !field.Name.EndsWith(suffix)) return null;

            return field.DeclaringType.GetProperty(field.Name[1..^suffix.Length], Flags);
        }

        // Whether the type itself is supported is left to SerializedObject.FindProperty
        private static bool IsSerialized(FieldInfo field)
        {
            if (field.IsInitOnly || field.IsNotSerialized) return false;

            return field.IsPublic || field.IsDefined(typeof(SerializeField)) || field.IsDefined(typeof(SerializeReference));
        }
    }
}
