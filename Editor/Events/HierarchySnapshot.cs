using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace UnnamedUiToolkit
{
    /// <summary>State of a GameObject and its parents. Unity only says that "something" changed, so this finds what.</summary>
    internal sealed class HierarchySnapshot
    {
        private sealed class Node
        {
            public GameObject Object;
            public string Name;
            public bool IsActive;
            public int SiblingIndex;
            public int[] Children;
            public int[] Components;
        }

        // From the object up to the root
        private readonly List<Node> Nodes = new();

        public HierarchySnapshot(GameObject start)
        {
            for (var current = start.transform; current != null; current = current.parent)
            {
                Nodes.Add(new Node
                {
                    Object = current.gameObject,
                    Name = current.name,
                    IsActive = current.gameObject.activeSelf,
                    SiblingIndex = current.GetSiblingIndex(),
                    Children = current.Cast<Transform>().Select(child => child.GetInstanceID()).ToArray(),
                    // Missing scripts are null
                    Components = current.GetComponents<Component>().Select(component => component == null ? 0 : component.GetInstanceID()).ToArray(),
                });
            }
        }

        public HierarchyChange CompareTo(HierarchySnapshot old)
        {
            var kind = HierarchyChangeKind.None;
            GameObject changed = null;

            for (var i = 0; i < Nodes.Count; i++)
            {
                // Everything above a new parent is different, comparing it says nothing
                if (i >= old.Nodes.Count || old.Nodes[i].Object != Nodes[i].Object) break;

                var oldParent = i + 1 < old.Nodes.Count ? old.Nodes[i + 1].Object : null;
                var newParent = i + 1 < Nodes.Count ? Nodes[i + 1].Object : null;

                // ReferenceEquals because a destroyed parent equals null
                var hasMoved = !ReferenceEquals(oldParent, newParent);
                var found = Compare(old.Nodes[i], Nodes[i], hasMoved);

                if (found != HierarchyChangeKind.None && changed == null)
                {
                    changed = Nodes[i].Object;
                }

                kind |= found;
            }

            return new HierarchyChange(kind, changed);
        }

        private static HierarchyChangeKind Compare(Node old, Node current, bool hasMoved)
        {
            var found = HierarchyChangeKind.None;

            if (hasMoved)
            {
                found |= HierarchyChangeKind.Parent;
            }
            else if (old.SiblingIndex != current.SiblingIndex)
            {
                found |= HierarchyChangeKind.SiblingOrder;
            }

            if (!old.Children.SequenceEqual(current.Children))
            {
                found |= HierarchyChangeKind.Children;
            }

            if (!old.Components.SequenceEqual(current.Components))
            {
                found |= HierarchyChangeKind.Components;
            }

            if (old.Name != current.Name)
            {
                found |= HierarchyChangeKind.Name;
            }

            if (old.IsActive != current.IsActive)
            {
                found |= HierarchyChangeKind.Active;
            }

            return found;
        }
    }
}
