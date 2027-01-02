using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;

namespace UnnamedUiToolkit
{
    /// <summary>Turns the attributes of a member into its options, and notes the ones that are used wrong.</summary>
    internal static class MemberSetup
    {
        /// <param name="type">Where its callbacks and conditions are looked for.</param>
        public static void Apply(Type type, MemberModel member, List<UnnamedUiToolkitAttribute> attributes)
        {
            member.Attributes = attributes;
            member.Label = ObjectNames.NicifyVariableName(member.Name);
            member.Percentage = member.FieldAttributes.Concat(member.OtherAttributes).OfType<PercentageAttribute>().FirstOrDefault();
            member.Line = FindLine(member);
            member.IsReadOnly = member.Button == null && !member.CanWrite;

            foreach (var attribute in attributes)
            {
                switch (attribute)
                {
                    case DisplayNameAttribute a: member.Label = a.Name ?? member.Label; break;
                    case OrderAttribute a: member.Order = a.Order; break;
                    case ReadOnlyAttribute: member.IsReadOnly = true; break;
                    case DefaultSerializerAttribute: member.UseDefaultDrawer = true; break;
                    case InlineAttribute: ApplyInline(); break;
                    case GroupAttribute a: ApplyGroup(a); break;
                    case OptionsAttribute a: ApplyOptions(a); break;
                    case ShowIfAttribute { IsAlwaysHidden: true }: member.IsHidden = true; break;
                    case ShowIfAttribute { MemberName: not null } a: member.ShowCondition = CreateCondition(a, "ShowIf"); break;
                    case EnableIfAttribute a: member.EnableCondition = CreateCondition(a, "EnableIf"); break;
                    case OnChangeAttribute a: member.OnChange = Find(a.MethodName, "OnChange"); break;
                    case OnExternalChangeAttribute a: member.OnExternalChange = Find(a.MethodName, "OnExternalChange"); break;
                }
            }

            void ApplyInline()
            {
                member.IsInline = TypeModel.IsNestable(member.ValueType) && !member.IsManagedReference;

                if (member.IsInline) return;

                member.Errors.Add($"[Inline] on '{type.Name}.{member.Name}': it only works on nested classes and structs.");
            }

            void ApplyGroup(GroupAttribute group)
            {
                member.Group = group;

                if (GroupView.IsAccentValid(group)) return;

                member.Errors.Add($"[Group] on '{type.Name}.{member.Name}': '{group.Accent}' isn't a color.");
            }

            void ApplyOptions(OptionsAttribute options)
            {
                member.Options = OptionsSource.Create(type, options, member.ValueType, out var error);

                if (error is null) return;

                member.Errors.Add($"[Options] on '{type.Name}.{member.Name}': {error}");
            }

            MemberCondition CreateCondition(ConditionAttribute attribute, string attributeName)
            {
                var condition = MemberCondition.Create(type, attribute, out var error);

                if (error != null)
                {
                    member.Errors.Add($"[{attributeName}] on '{type.Name}.{member.Name}': {error}");
                }

                return condition;
            }

            Callback Find(string name, string attribute)
            {
                var callback = Callback.Find(type, name, member.ValueType, out var error);

                if (error != null)
                {
                    member.Errors.Add($"[{attribute}] on '{type.Name}.{member.Name}': {error}");
                }

                return callback;
            }
        }

        /// <summary>Where the first attribute is written, 0 when there is none.</summary>
        private static int FindLine(MemberModel member)
        {
            var lines = member.Attributes.Select(attribute => attribute.Line).ToList();

            if (member.Percentage != null)
            {
                lines.Add(member.Percentage.Line);
            }

            return lines.Where(line => line > 0).DefaultIfEmpty(0).Min();
        }
    }
}
