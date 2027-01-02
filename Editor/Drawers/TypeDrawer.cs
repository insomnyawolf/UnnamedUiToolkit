using System;
using UnityEngine.UIElements;

namespace UnnamedUiToolkit
{
    /// <summary>Use <see cref="TypeDrawer{T}"/>.</summary>
    public abstract class TypeDrawer
    {
        internal abstract Type TargetType { get; }

        internal abstract VisualElement DrawBefore(DrawContext context);
        internal abstract VisualElement DrawAfter(DrawContext context);

        // Only this assembly can add other kinds
        internal TypeDrawer() { }
    }

    /// <summary>
    /// Inherit from it to add UI around the members of a class and the ones that inherit from it.
    /// It is found automatically, so the class doesn't need an attribute for it.
    /// One instance is shared, so don't keep state in it.
    /// </summary>
    public abstract class TypeDrawer<T> : TypeDrawer
    {
        internal sealed override Type TargetType => typeof(T);

        /// <summary>Added above the members, and below what the attributes of the class add. Can be null.</summary>
        /// <param name="target">The first one when several are selected.</param>
        public virtual VisualElement Before(T target, DrawContext context) => null;

        /// <summary>Added below the members. Can be null.</summary>
        /// <param name="target">The first one when several are selected.</param>
        public virtual VisualElement After(T target, DrawContext context) => null;

        internal sealed override VisualElement DrawBefore(DrawContext context) => Before((T)context.Value, context);
        internal sealed override VisualElement DrawAfter(DrawContext context) => After((T)context.Value, context);
    }
}
