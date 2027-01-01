namespace UnnamedUiToolkit
{
    /// <summary>
    /// Location of a member starting from the inspected object.
    /// Always resolved from the live target, never from SerializedProperty.boxedValue, which returns copies.
    /// </summary>
    internal sealed class MemberPath
    {
        public MemberPath Parent { get; }
        public MemberModel Member { get; }
        public string Path { get; }
        /// <summary>Path for SerializedObject.FindProperty, null when any step isn't serialized.</summary>
        public string SerializedPath { get; }

        public MemberPath(MemberPath parent, MemberModel member)
        {
            Parent = parent;
            Member = member;
            Path = parent is null ? member.Name : $"{parent.Path}.{member.Name}";

            if (member.SerializedName is null) return;

            if (parent is null)
            {
                SerializedPath = member.SerializedName;
            }
            else if (parent.SerializedPath != null)
            {
                SerializedPath = $"{parent.SerializedPath}.{member.SerializedName}";
            }
        }

        /// <summary>Object that contains the member, null if something on the way is null.</summary>
        public object GetOwner(object target) => Parent is null ? target : Parent.GetValue(target);

        public object GetValue(object target)
        {
            var owner = GetOwner(target);

            return owner is null ? null : Member.Get(owner);
        }

        public void SetValue(object target, object value)
        {
            var owner = GetOwner(target);

            if (owner is null) return;

            Member.Set(owner, value);
            StoreOwner(target, owner);
        }

        /// <summary>Writes back the value of this member when it is a struct, after changing its boxed copy.</summary>
        public void StoreCopy(object target, object value)
        {
            if (value.GetType().IsValueType && Member.CanWrite)
            {
                SetValue(target, value);
            }
        }

        /// <summary>Struct owners are boxed copies, so after changing one it has to be written back.</summary>
        public void StoreOwner(object target, object owner)
        {
            Parent?.StoreCopy(target, owner);
        }
    }
}
