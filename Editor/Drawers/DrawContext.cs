using System.Collections.Generic;
using UnityEditor;

namespace UnnamedUiToolkit
{
    /// <summary>Where an attribute was found.</summary>
    public sealed class DrawContext
    {
        private readonly MemberPath MemberPath;

        public SerializedObject SerializedObject { get; }
        /// <summary>The inspected object, the first one when there are several.</summary>
        public UnityEngine.Object Target => SerializedObject.targetObject;
        /// <summary>The annotated member. On a nested class, the member that holds it. Null on the inspected class.</summary>
        public MemberModel Member => MemberPath?.Member;
        /// <summary>For example "Settings.Speed", empty on the inspected class.</summary>
        public string Path => MemberPath?.Path ?? "";
        /// <summary>The object that contains the member, right now.</summary>
        public object Owner => MemberPath is null ? Target : MemberPath.GetOwner(Target);
        /// <summary>The same for every selected object, without the ones that are null.</summary>
        public IEnumerable<object> Owners
        {
            get
            {
                foreach (var target in SerializedObject.targetObjects)
                {
                    var owner = MemberPath is null ? target : MemberPath.GetOwner(target);

                    if (owner != null) yield return owner;
                }
            }
        }

        /// <summary>The value, right now. Null on buttons.</summary>
        public object Value => MemberPath is null ? Target : Member.Button != null ? null : MemberPath.GetValue(Target);

        internal DrawContext(SerializedObject serializedObject, MemberPath path)
        {
            SerializedObject = serializedObject;
            MemberPath = path;
        }
    }
}
