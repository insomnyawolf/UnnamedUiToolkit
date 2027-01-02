using System;
using System.Collections.Generic;
using System.Linq;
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
            var context = new DrawContext(Serialized, parent, isOnClass: true);

            Decorate(container, model.Decorations, context, () =>
            {
                AddFromTypeDrawers(container, model, context, drawer => drawer.DrawBefore(context));

                foreach (var error in model.Errors)
                {
                    container.Add(new HelpBox(error, HelpBoxMessageType.Error));
                }

                var memberContainer = container;
                var groups = new List<GroupView>();

                foreach (var member in model.Members)
                {
                    var path = new MemberPath(parent, member);

                    if (member.Group != null)
                    {
                        var group = new GroupView(member.Group, $"{TargetType.FullName}/{path.Path}");

                        groups.Add(group);
                        container.Add(group);
                        memberContainer = group;
                    }

                    AddMember(memberContainer, path);
                }

                foreach (var group in groups)
                {
                    group.HideWhileEmpty();
                }

                AddFromTypeDrawers(container, model, context, drawer => drawer.DrawAfter(context));
            });
        }

        private void AddFromTypeDrawers(VisualElement container, TypeModel model, DrawContext context, Func<TypeDrawer, VisualElement> create)
        {
            foreach (var drawer in model.Drawers)
            {
                VisualElement element;

                try
                {
                    element = create(drawer);
                }
                catch (Exception e)
                {
                    Debug.LogException(e, Target);
                    element = new HelpBox($"'{drawer.GetType().Name}' on '{PlaceName(context)}' failed: {e.Message}", HelpBoxMessageType.Error);
                }

                if (element != null)
                {
                    container.Add(element);
                }
            }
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

            Decorate(group, decorations, new DrawContext(Serialized, path, isOnClass: false), () => group.Add(element));
        }

        /// <summary>Lets the drawers of the attributes add things around the content.</summary>
        private void Decorate(VisualElement container, IReadOnlyList<Attribute> attributes, DrawContext context, Action addContent)
        {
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
                    container.Add(new HelpBox($"[{attribute.GetType().Name}] on '{PlaceName(context)}' can't be drawn: {e.Message}", HelpBoxMessageType.Error));
                }
            }
        }

        private string PlaceName(DrawContext context) => context.Member is null ? TargetType.Name : context.Path;

        private VisualElement CreateMember(MemberPath path)
        {
            var member = path.Member;

            if (member.Button != null) return CreateButton(path);

            var property = path.SerializedPath is null ? null : Serialized.FindProperty(path.SerializedPath);

            if (property == null)
            {
                // Public but not serializable, like a Dictionary
                if (!member.IsMarked) return null;

                if (member.UseDefaultDrawer)
                {
                    return new HelpBox($"'{path.Path}' isn't serialized, so it has no default drawer.", HelpBoxMessageType.Warning);
                }
            }

            if (member.Options != null && !member.UseDefaultDrawer)
            {
                var context = new DrawContext(Serialized, path, isOnClass: false);

                return OptionsControl.Create(context, property, value => SaveToAll(path, value));
            }

            if (IsPercentage(member, property)) return CreatePercentage(path, property);
            if (IsNested(member, property)) return CreateNested(path, property);

            return CreateValue(path, property);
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

        // In the methods below, the property is null when the member isn't serialized

        private VisualElement CreateValue(MemberPath path, SerializedProperty property)
        {
            var member = path.Member;

            if (property != null)
            {
                var field = new PropertyField(property, member.Label);

                // Needed because nested members are created after the inspector was bound
                field.BindProperty(property);

                return field;
            }

            if (RuntimeControls.TryCreate(member.ValueType, member.Label, value => SaveToAll(path, value), out var control))
            {
                RuntimeBinding.Attach(control.Element, () => control.Show(path.GetValue(Target)));

                return control.Element;
            }

            return CreateReadOnlyText(path);
        }

        /// <summary>For types that have no control.</summary>
        private TextField CreateReadOnlyText(MemberPath path)
        {
            var text = new TextField(path.Member.Label) { isReadOnly = true };

            text.AddToClassList(TextField.alignedFieldUssClassName);
            RuntimeBinding.Attach(text, () => text.SetValueWithoutNotify(path.GetValue(Target)?.ToString() ?? "None"));

            return text;
        }

        private void SaveToAll(MemberPath path, object value) =>
            Tracker?.Edit($"Changed {path.Member.Label}", path.Path, target => path.SetValue(target, value));

        private static bool IsPercentage(MemberModel member, SerializedProperty property)
        {
            if (member.Percentage == null || member.UseDefaultDrawer) return false;

            var isList = property != null && property.isArray && member.ValueType != typeof(string);

            // Unity gives the attributes of a list to its elements, so PercentageDrawer draws those.
            // It doesn't see the attributes of a property, only the ones of its field
            var isForTheElements = isList && member.FieldAttributes.Contains(member.Percentage);

            return !isForTheElements;
        }

        private VisualElement CreatePercentage(MemberPath path, SerializedProperty property)
        {
            var type = path.Member.ValueType;

            if (type == typeof(float)) return CreatePercentage<float>(path, property);
            if (type == typeof(double)) return CreatePercentage<double>(path, property);

            return new HelpBox(Percentages.WrongType, HelpBoxMessageType.Error);
        }

        private VisualElement CreatePercentage<T>(MemberPath path, SerializedProperty property)
        {
            var field = new PercentageField<T>(path.Member.Label, path.Member.Percentage);

            if (property != null)
            {
                field.AddToClassList(BaseField<T>.alignedFieldUssClassName);
                field.BindProperty(property);

                return field;
            }

            var control = RuntimeControls.Connect(field, value => SaveToAll(path, value), value => (T)value);

            RuntimeBinding.Attach(field, () =>
            {
                // There is no value while the object that contains it is null
                if (path.GetValue(Target) is T value)
                {
                    control.Show(value);
                }
            });

            return field;
        }

        private static bool IsNested(MemberModel member, SerializedProperty property)
        {
            if (property == null) return TypeModel.IsNestable(member.ValueType);
            if (member.UseDefaultDrawer || member.IsManagedReference) return false;

            // Unity's drawer always adds a foldout, so inline members can't use it
            return member.IsInline || TypeModel.HasFeatures(member.ValueType);
        }

        private NestedView CreateNested(MemberPath path, SerializedProperty property)
        {
            var isSerialized = property != null;
            var isInsideItself = IsInsideItself(path);
            var isOpenByDefault = isSerialized && !isInsideItself;
            var isInline = path.Member.IsInline && !isInsideItself;

            return new NestedView(this, path, isSerialized, isOpenByDefault, isInline);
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
