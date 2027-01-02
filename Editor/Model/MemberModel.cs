using System;
using System.Collections.Generic;
using System.Reflection;

namespace UnnamedUiToolkit
{
    /// <summary>Everything known about a member from its declaration. Shared by all editors, so it holds no UI state.</summary>
    public sealed class MemberModel
    {
        private readonly Lazy<Func<object, object>> Getter;
        private readonly Lazy<Action<object, object>> Setter;

        public string Name { get; internal set; }
        public string Label { get; internal set; }
        public Type ValueType { get; internal set; }
        public IReadOnlyList<UnnamedUiToolkitAttribute> Attributes { get; internal set; }
        /// <summary>Every attribute on the field. Unity's own decorators see only these.</summary>
        public IReadOnlyList<Attribute> FieldAttributes { get; internal set; } = Array.Empty<Attribute>();
        /// <summary>Every attribute on the property or method.</summary>
        public IReadOnlyList<Attribute> OtherAttributes { get; internal set; } = Array.Empty<Attribute>();
        /// <summary>Name Unity serializes it under, null when it follows no serialization rule.</summary>
        public string SerializedName { get; internal set; }
        public bool IsManagedReference { get; internal set; }
        /// <summary>Only set on buttons.</summary>
        public MethodInfo Button { get; internal set; }
        public bool IsHidden { get; internal set; }
        public bool IsReadOnly { get; internal set; }
        public bool UseDefaultDrawer { get; internal set; }
        /// <summary>From [Inline], the nested members are shown without a foldout.</summary>
        public bool IsInline { get; internal set; }
        /// <summary>From [Group], null when it stays in the group of the member before it.</summary>
        public GroupAttribute Group { get; internal set; }
        /// <summary>From [Percentage], null when it is a normal number.</summary>
        public PercentageAttribute Percentage { get; internal set; }
        /// <summary>From [Options], null when any value can be written.</summary>
        public OptionsSource Options { get; internal set; }
        public int Order { get; internal set; }
        public Callback OnChange { get; internal set; }
        public Callback OnExternalChange { get; internal set; }
        /// <summary>From [ShowIf], null when it is always visible.</summary>
        public MemberCondition ShowCondition { get; internal set; }
        /// <summary>From [EnableIf], null when it doesn't depend on anything.</summary>
        public MemberCondition EnableCondition { get; internal set; }
        public List<string> Errors { get; } = new();

        public bool IsMarked => Attributes.Count > 0 || Percentage != null;
        public bool CanWrite => Setter != null;
        public bool HasEvents => OnChange != null || OnExternalChange != null;

        /// <summary>Attributes to draw here. PropertyField takes care of some of them by itself.</summary>
        internal IEnumerable<Attribute> GetDecorations(bool usesPropertyField)
        {
            foreach (var attribute in OtherAttributes)
            {
                if (AttributeDrawers.Find(attribute) != null) yield return attribute;
            }

            foreach (var attribute in FieldAttributes)
            {
                var drawer = AttributeDrawers.Find(attribute);

                if (drawer != null && !(usesPropertyField && drawer.IsDrawnByUnity)) yield return attribute;
            }
        }

        // Used only while sorting
        internal int Line;
        internal int AccessorToken;

        internal MemberModel(MemberInfo readable, MemberInfo writable, Type valueType)
        {
            ValueType = valueType;

            if (readable != null)
            {
                Getter = new(() => Accessors.Getter(readable));
            }

            if (writable != null)
            {
                Setter = new(() => Accessors.Setter(writable, valueType));
            }
        }

        public object Get(object owner) => Getter.Value(owner);
        public void Set(object owner, object value) => Setter.Value(owner, value);
    }
}
