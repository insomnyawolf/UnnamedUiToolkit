using System;
using System.Collections.Generic;
using UnityEditor;

namespace UnnamedUiToolkit
{
    /// <summary>An inspected object, and what its members had the last time they were read.</summary>
    internal sealed class TrackedTarget
    {
        public readonly UnityEngine.Object Object;
        public readonly SerializedObject Serialized;

        private readonly Dictionary<MemberPath, MemberState> Snapshot = new();
        private string StepStart;

        public TrackedTarget(UnityEngine.Object target)
        {
            Object = target;
            Serialized = new SerializedObject(target);
        }

        public void RememberStepStart() => StepStart = ReadAll();

        public bool IsAsInStepStart() => StepStart == ReadAll();

        private string ReadAll() => Object == null ? null : EditorJsonUtility.ToJson(Object);

        public SerializedProperty Find(MemberPath path) =>
            path.SerializedPath is null ? null : Serialized.FindProperty(path.SerializedPath);

        public void Take(List<MemberPath> watched)
        {
            Serialized.Update();

            foreach (var path in watched)
            {
                Snapshot[path] = Read(path);
            }
        }

        public List<TrackedChange> TakeChanges(List<MemberPath> watched, ChangeSource source)
        {
            var changes = new List<TrackedChange>();

            Serialized.Update();

            foreach (var path in watched)
            {
                var old = Snapshot[path];
                var current = Read(path);

                Snapshot[path] = current;

                if (current.IsSameAs(old)) continue;

                var memberChange = new MemberChange(path.Path, old.Value, current.Value, source);

                changes.Add(new TrackedChange(path, memberChange));
            }

            return changes;
        }

        private MemberState Read(MemberPath path)
        {
            using var property = Find(path);

            object value = null;

            try
            {
                value = path.GetValue(Object);
            }
            catch (Exception)
            {
                // A throwing getter is reported where it is drawn
            }

            return new MemberState(value, property?.contentHash);
        }
    }
}
