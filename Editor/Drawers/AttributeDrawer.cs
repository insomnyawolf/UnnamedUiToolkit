using System;
using UnityEngine.UIElements;

namespace UnnamedUiToolkit
{
    /// <summary>Use <see cref="AttributeDrawer{TAttribute}"/>.</summary>
    public abstract class AttributeDrawer
    {
        internal abstract Type AttributeType { get; }

        /// <summary>PropertyField already draws it when it is on a serialized field.</summary>
        internal virtual bool IsDrawnByUnity => false;

        /// <summary>Ignore the attribute when it is on a class.</summary>
        internal virtual bool IsForMembersOnly => false;

        internal abstract VisualElement DrawBefore(Attribute attribute, DrawContext context);
        internal abstract VisualElement DrawAfter(Attribute attribute, DrawContext context);
        internal abstract void DrawModify(Attribute attribute, VisualElement container, DrawContext context);

        // Only this assembly can add other kinds
        internal AttributeDrawer() { }
    }

    /// <summary>
    /// Inherit from it to give an attribute a look. It is found automatically, and works on
    /// classes, fields, properties and buttons. One instance is shared, so don't keep state in it.
    /// </summary>
    public abstract class AttributeDrawer<TAttribute> : AttributeDrawer
        where TAttribute : Attribute
    {
        internal sealed override Type AttributeType => typeof(TAttribute);

        /// <summary>Added above the member, or above all of them when it is on a class. Can be null.</summary>
        public virtual VisualElement Before(TAttribute attribute, DrawContext context) => null;

        /// <summary>Added below the member, or below all of them when it is on a class. Can be null.</summary>
        public virtual VisualElement After(TAttribute attribute, DrawContext context) => null;

        /// <summary>Changes what was created. The container has the member and everything added around it.</summary>
        public virtual void Modify(TAttribute attribute, VisualElement container, DrawContext context) { }

        internal sealed override VisualElement DrawBefore(Attribute attribute, DrawContext context) => Before((TAttribute)attribute, context);
        internal sealed override VisualElement DrawAfter(Attribute attribute, DrawContext context) => After((TAttribute)attribute, context);
        internal sealed override void DrawModify(Attribute attribute, VisualElement container, DrawContext context) => Modify((TAttribute)attribute, container, context);
    }
}
