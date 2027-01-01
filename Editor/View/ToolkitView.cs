using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

namespace UnnamedUiToolkit
{
    /// <summary>The generated UI of one or more objects of the same type.</summary>
    public sealed class ToolkitView : EventHandlingElement
    {
        private const long PollMilliseconds = 200;

        private readonly SerializedObject Serialized;
        private readonly VisualElement ErrorContainer = new();
        private readonly Dictionary<string, HelpBox> CallbackMessages = new();

        // By path. Reopening a foldout creates its fields again and replaces them here
        private readonly Dictionary<string, VisualElement> Fields = new();

        // True from an input event until the next tick, some controls apply their changes late
        private bool IsUserActing;

        internal UnityEngine.Object Target => Serialized.targetObject;
        internal Type TargetType { get; }

        /// <summary>Only exists while the view is on a window.</summary>
        internal ChangeTracker Tracker { get; private set; }

        public ToolkitView(SerializedObject serializedObject)
        {
            Serialized = serializedObject;
            TargetType = Target.GetType();

            AddToClassList(InspectorElement.ussClassName);
            Add(ErrorContainer);
            AddMembers(this, TypeModel.For(TargetType), null);

            RegisterCallback<AttachToPanelEvent>(_ => Start());
            RegisterCallback<DetachFromPanelEvent>(_ => Stop());

            schedule.Execute(() =>
            {
                if (!IsUserActing)
                {
                    Tracker?.Sync(ChangeSource.External);
                }
            }).Every(PollMilliseconds);
        }

        private void Start()
        {
            Stop();

            Tracker = new ChangeTracker(Serialized.targetObjects);
            Tracker.CallbackFinished += ShowCallbackResult;
            Tracker.CallbacksRan += UpdateSerialized;

            Undo.undoRedoPerformed += OnUndo;
        }

        private void Stop()
        {
            Undo.undoRedoPerformed -= OnUndo;

            Tracker?.Dispose();
            Tracker = null;
            IsUserActing = false;
        }

        private void OnUndo() => Tracker?.SyncUndo();

        private void UpdateSerialized()
        {
            if (Target != null)
            {
                Serialized.Update();
            }
        }

        // An input event goes down through here, reaches the control that applies it, and comes back up.
        // Whatever was already different on the way down was not done by the user.

        [EventInterest(EventInterestOptions.AllEventTypes)]
        protected override void HandleEventTrickleDown(EventBase evt)
        {
            base.HandleEventTrickleDown(evt);

            if (Tracker is null || !IsInput(evt)) return;

            if (IsUserActing)
            {
                Tracker.SyncUserAction();
                return;
            }

            Tracker.BeginUserAction();
            IsUserActing = true;

            schedule.Execute(() =>
            {
                Tracker?.SyncUserAction();
                IsUserActing = false;
            });
        }

        [EventInterest(EventInterestOptions.AllEventTypes)]
        protected override void HandleEventBubbleUp(EventBase evt)
        {
            base.HandleEventBubbleUp(evt);

            if (IsInput(evt))
            {
                Tracker?.SyncUserAction();
            }
        }

        private static bool IsInput(EventBase evt)
        {
            if (evt is PointerMoveEvent move) return move.pressedButtons != 0;
            if (evt is PointerDownEvent or PointerUpEvent or ClickEvent or KeyDownEvent or DragPerformEvent or IMGUIEvent or ExecuteCommandEvent or NavigationSubmitEvent) return true;

            var type = evt.GetType();

            return type.IsGenericType && type.GetGenericTypeDefinition() == typeof(ChangeEvent<>);
        }

        internal void AddMembers(VisualElement container, TypeModel model, MemberPath parent)
        {
            Decorate(container, model.Decorations, parent, () =>
            {
                foreach (var error in model.Errors)
                {
                    container.Add(new HelpBox(error, HelpBoxMessageType.Error));
                }

                var memberContainer = container;

                foreach (var member in model.Members)
                {
                    if (member.Group != null)
                    {
                        memberContainer = new GroupView(member.Group);
                        container.Add(memberContainer);
                    }

                    AddMember(memberContainer, new MemberPath(parent, member));
                }
            });
        }

        private void AddMember(VisualElement container, MemberPath path)
        {
            var member = path.Member;

            foreach (var error in member.Errors)
            {
                container.Add(new HelpBox(error, HelpBoxMessageType.Error));
            }

            if (member.IsHidden) return;

            if (member.IsInline && IsInsideItself(path))
            {
                container.Add(new HelpBox($"[Inline] on '{path.Path}': it contains itself, so it would never end.", HelpBoxMessageType.Error));
            }

            VisualElement element;

            try
            {
                element = CreateMember(path);
            }
            catch (Exception e)
            {
                Debug.LogException(e, Target);
                element = new HelpBox($"'{member.Name}' can't be shown: {e.Message}", HelpBoxMessageType.Error);
            }

            if (element is null) return;

            element.name = member.Name;
            Fields[path.Path] = element;

            if (member.IsReadOnly)
            {
                element.SetEnabled(false);
            }

            var decorations = new List<Attribute>(member.GetDecorations(usesPropertyField: element is PropertyField));

            if (decorations.Count == 0)
            {
                container.Add(element);
                return;
            }

            var group = new VisualElement();

            container.Add(group);
            Decorate(group, decorations, path, () => group.Add(element));
        }

        /// <summary>Lets the drawers of the attributes add things around the content.</summary>
        private void Decorate(VisualElement container, IReadOnlyList<Attribute> attributes, MemberPath path, Action addContent)
        {
            var context = new DrawContext(Serialized, path);

            foreach (var attribute in attributes)
            {
                Try(attribute, drawer => AddIfAny(drawer.DrawBefore(attribute, context)));
            }

            addContent();

            foreach (var attribute in attributes)
            {
                Try(attribute, drawer => AddIfAny(drawer.DrawAfter(attribute, context)));
            }

            foreach (var attribute in attributes)
            {
                Try(attribute, drawer => drawer.DrawModify(attribute, container, context));
            }

            void AddIfAny(VisualElement element)
            {
                if (element != null)
                {
                    container.Add(element);
                }
            }

            void Try(Attribute attribute, Action<AttributeDrawer> action)
            {
                try
                {
                    action(AttributeDrawers.Find(attribute));
                }
                catch (Exception e)
                {
                    Debug.LogException(e, Target);
                    container.Add(new HelpBox($"[{attribute.GetType().Name}] on '{path?.Path ?? TargetType.Name}' can't be drawn: {e.Message}", HelpBoxMessageType.Error));
                }
            }
        }

        private VisualElement CreateMember(MemberPath path)
        {
            var member = path.Member;

            if (member.Button != null) return CreateButton(path);

            var property = path.SerializedPath is null ? null : Serialized.FindProperty(path.SerializedPath);

            if (property != null)
            {
                // Unity's drawer always adds a foldout, so inline members can't use it
                var needsToolkit = member.IsInline || TypeModel.HasFeatures(member.ValueType);

                if (!member.UseDefaultDrawer && !member.IsManagedReference && needsToolkit)
                {
                    return CreateNested(path, isSerialized: true, openByDefault: !IsInsideItself(path));
                }

                var field = new PropertyField(property, member.Label);

                // Needed because nested members are created after the inspector was bound
                field.BindProperty(property);

                return field;
            }

            // Public but not serializable, like a Dictionary
            if (!member.IsMarked) return null;

            if (member.UseDefaultDrawer)
            {
                return new HelpBox($"'{path.Path}' isn't serialized, so it has no default drawer.", HelpBoxMessageType.Warning);
            }

            return CreateRuntime(path);
        }

        private VisualElement CreateButton(MemberPath path)
        {
            var member = path.Member;

            var button = new Button(() => Tracker?.Edit(member.Label, path.Path, target =>
            {
                var owner = path.GetOwner(target);

                if (owner is null) return;

                Callback.Call(member.Button, owner);
                path.StoreOwner(target, owner);
            }))
            { text = member.Label };

            button.SetEnabled(member.Errors.Count == 0);

            return button;
        }

        private VisualElement CreateRuntime(MemberPath path)
        {
            var member = path.Member;

            void Edited(object value) => Tracker?.Edit($"Changed {member.Label}", path.Path, target => path.SetValue(target, value));

            if (RuntimeControls.TryCreate(member.ValueType, member.Label, Edited, out var control))
            {
                RuntimeBinding.Attach(control.Element, () => control.Show(path.GetValue(Target)));

                return control.Element;
            }

            if (TypeModel.IsNestable(member.ValueType))
            {
                return CreateNested(path, isSerialized: false, openByDefault: false);
            }

            var text = new TextField(member.Label) { isReadOnly = true };

            text.AddToClassList(TextField.alignedFieldUssClassName);
            RuntimeBinding.Attach(text, () => text.SetValueWithoutNotify(path.GetValue(Target)?.ToString() ?? "None"));

            return text;
        }

        private NestedView CreateNested(MemberPath path, bool isSerialized, bool openByDefault)
        {
            var isInline = path.Member.IsInline && !IsInsideItself(path);

            return new NestedView(this, path, isSerialized, openByDefault, isInline);
        }

        private static bool IsInsideItself(MemberPath path)
        {
            for (var parent = path.Parent; parent != null; parent = parent.Parent)
            {
                if (parent.Member.ValueType == path.Member.ValueType) return true;
            }

            return false;
        }

        private void ShowCallbackResult(string key, Exception error)
        {
            if (CallbackMessages.Remove(key, out var old))
            {
                old.RemoveFromHierarchy();
            }

            if (error is null) return;

            CallbackMessages[key] = AddCallbackMessage(key, error);
        }

        private HelpBox AddCallbackMessage(string key, Exception error)
        {
            var level = error is CallbackException callbackError ? callbackError.Level : MessageLevel.Error;

            if (Fields.TryGetValue(key, out var field) && MessagePopover.CanShowOn(field))
            {
                var popover = new MessagePopover(field, error.Message, level);

                // The last one is drawn over the rest
                Add(popover);

                return popover;
            }

            // Hierarchy callbacks have no field, and hidden fields have no place for it
            var title = level == MessageLevel.Error ? $"'{key}' failed" : $"'{key}'";
            var box = new HelpBox($"{title}: {error.Message}", MessagePopover.IconFor(level));

            ErrorContainer.Add(box);

            return box;
        }
    }
}
