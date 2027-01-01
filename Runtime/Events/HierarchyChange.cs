using System;
using UnityEngine;

namespace UnnamedUiToolkit
{
    [Flags]
    public enum HierarchyChangeKind
    {
        None = 0,
        /// <summary>The object or one of its parents was moved under another parent.</summary>
        Parent = 1,
        SiblingOrder = 2,
        /// <summary>Direct children were added, removed or reordered.</summary>
        Children = 4,
        Components = 8,
        Name = 16,
        Active = 32,
    }

    public readonly struct HierarchyChange
    {
        public HierarchyChangeKind Kind { get; }
        /// <summary>The closest object that changed: the inspected one or one of its parents.</summary>
        public GameObject Changed { get; }

        public HierarchyChange(HierarchyChangeKind kind, GameObject changed)
        {
            Kind = kind;
            Changed = changed;
        }
    }
}
