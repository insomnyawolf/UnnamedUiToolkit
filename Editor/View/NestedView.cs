using System;
using UnityEditor;
using UnityEngine.UIElements;

namespace UnnamedUiToolkit
{
    /// <summary>
    /// Foldout with the members of a nested object. They are only created while it is open.
    /// When it is inline it is always open and only the members are visible.
    /// </summary>
    internal sealed class NestedView : Foldout
    {
        private readonly ToolkitView View;
        private readonly MemberPath Path;
        private readonly bool IsSerialized;
        private readonly bool IsInline;

        private enum State { Closed, Null, Members }

        private State? Current;

        public NestedView(ToolkitView view, MemberPath path, bool isSerialized, bool openByDefault, bool isInline)
        {
            View = view;
            Path = path;
            IsSerialized = isSerialized;
            IsInline = isInline;

            if (isInline)
            {
                RemoveFoldout();
            }
            else
            {
                SetUpFoldout(openByDefault);
            }

            // Serialized objects are never null for Unity, so there is nothing to watch
            if (isSerialized)
            {
                Refresh();
            }
            else
            {
                RuntimeBinding.Attach(this, Refresh);
            }
        }

        private void SetUpFoldout(bool openByDefault)
        {
            var key = $"UnnamedUiToolkit/{View.TargetType.FullName}/{Path.Path}";

            text = Path.Member.Label;
            SetValueWithoutNotify(SessionState.GetBool(key, openByDefault));

            this.RegisterValueChangedCallback(changeEvent =>
            {
                if (changeEvent.target != this) return;

                SessionState.SetBool(key, changeEvent.newValue);
                Refresh();
            });
        }

        private void RemoveFoldout()
        {
            SetValueWithoutNotify(true);

            this.Q<Toggle>().style.display = DisplayStyle.None;
            contentContainer.style.marginLeft = 0;
        }

        private void Refresh()
        {
            var state = !value ? State.Closed
                : !IsSerialized && Path.GetValue(View.Target) is null ? State.Null
                : State.Members;

            if (state == Current) return;

            Current = state;
            Clear();

            if (state == State.Members)
            {
                View.AddMembers(contentContainer, TypeModel.For(Path.Member.ValueType), Path);
            }

            if (state == State.Null)
            {
                AddCreate();
            }
        }

        private void AddCreate()
        {
            var type = Path.Member.ValueType;

            // Without the foldout nothing else says what is missing
            var message = IsInline ? $"{Path.Member.Label}: None" : "None";

            Add(new Label(message));

            if (Path.Member.IsReadOnly || type.GetConstructor(Type.EmptyTypes) is null) return;

            Add(new Button(() =>
            {
                View.Tracker?.Edit($"Create {Path.Member.Label}", Path.Path, target =>
                {
                    if (Path.GetValue(target) is null)
                    {
                        Path.SetValue(target, Activator.CreateInstance(type));
                    }
                });

                Refresh();
            }) { text = "Create" });
        }
    }
}
