using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEngine;

namespace UnnamedUiToolkit
{
    /// <summary>
    /// Finds out which members changed by comparing snapshots, and runs their callbacks.
    /// It doesn't depend on which control made the change, or on there being one.
    /// </summary>
    internal sealed class ChangeTracker : IDisposable
    {
        private const int MaxCallbacksPerChange = 256;

        // Several can follow the same object: more than one inspector, or the hierarchy monitor
        private static readonly List<ChangeTracker> Active = new();

        private readonly List<TrackedTarget> Targets = new();
        private readonly List<MemberPath> Watched = new();
        private readonly List<(MemberPath Owner, MethodInfo Method)> HierarchyCallbacks = new();

        private const int NoUndoGroup = -1;

        private bool IsRunning;

        // The undo step of what the user is doing. A long action, like dragging a slider, is a single one
        private int UserUndoGroup = NoUndoGroup;

        // True when a callback of the last change threw
        private bool WasRefused;

        /// <summary>Key of what ran, and its exception or null when it went well.</summary>
        public event Action<string, Exception> CallbackFinished;

        /// <summary>Raised after callbacks ran, so views can refresh.</summary>
        public event Action CallbacksRan;

        public ChangeTracker(UnityEngine.Object[] targets)
        {
            foreach (var target in targets)
            {
                if (target != null)
                {
                    Targets.Add(new TrackedTarget(target));
                }
            }

            if (Targets.Count == 0) return;

            Watch(TypeModel.For(Targets[0].Object.GetType()), null, new HashSet<Type>());

            foreach (var target in Targets)
            {
                target.Take(Watched);
            }

            Active.Add(this);
        }

        /// <summary>True if the type, or anything nested in it, has [OnHierarchyChange].</summary>
        public static bool HasHierarchyCallbacks(Type type)
        {
            return Search(type, new HashSet<Type>());

            static bool Search(Type type, HashSet<Type> visited)
            {
                if (!visited.Add(type)) return false;

                var model = TypeModel.For(type);

                return model.HierarchyCallbacks.Count > 0
                    || model.Members.Any(member => member.Button == null && TypeModel.HasFeatures(member.ValueType) && Search(member.ValueType, visited));
            }
        }

        public void Dispose()
        {
            Active.Remove(this);

            foreach (var target in Targets)
            {
                target.Serialized.Dispose();
            }

            Targets.Clear();
        }

        private void Watch(TypeModel model, MemberPath parent, HashSet<Type> parents)
        {
            foreach (var method in model.HierarchyCallbacks)
            {
                HierarchyCallbacks.Add((parent, method));
            }

            foreach (var member in model.Members)
            {
                if (member.Button != null) continue;

                var path = new MemberPath(parent, member);

                using var property = Targets[0].Find(path);

                // Not drawn either: Unity can't serialize it and nobody asked for it
                if (property is null && !member.IsMarked) continue;

                if (member.HasEvents)
                {
                    Watched.Add(path);
                }

                if (member.UseDefaultDrawer || member.IsManagedReference || !TypeModel.HasFeatures(member.ValueType)) continue;

                // Unity limits the depth of serialized types, runtime ones could go on forever
                if (property is null && parents.Contains(member.ValueType)) continue;

                var added = parents.Add(member.ValueType);

                Watch(TypeModel.For(member.ValueType), path, parents);

                if (added)
                {
                    parents.Remove(member.ValueType);
                }
            }
        }

        /// <summary>Call it before the user changes something.</summary>
        public void BeginUserAction()
        {
            Sync(ChangeSource.External);

            var currentGroup = Undo.GetCurrentGroup();

            // Still the same step, so it began before this
            if (currentGroup == UserUndoGroup) return;

            UserUndoGroup = currentGroup;

            foreach (var target in Targets)
            {
                target.RememberStepStart();
            }
        }

        /// <summary>
        /// Handles what the user just changed, and joins it with what the callbacks change in a single undo step.
        /// </summary>
        public void SyncUserAction()
        {
            WasRefused = false;

            var hasChanges = Sync(ChangeSource.User);

            if (!hasChanges || UserUndoGroup == NoUndoGroup) return;

            // Only when nothing is left of the step. It can also have valid changes from before the refused one
            if (WasRefused && Targets.All(target => target.IsAsInStepStart()))
            {
                Undo.RevertAllDownToGroup(UserUndoGroup);
                CallbacksRan?.Invoke();
                return;
            }

            // Unity can close the step of the edit before the callbacks run.
            // Undo would then stop at the value that a callback corrected
            Undo.CollapseUndoOperations(UserUndoGroup);
        }

        public void SyncUndo()
        {
            // The step from before doesn't exist anymore
            UserUndoGroup = NoUndoGroup;

            Sync(ChangeSource.Undo);
        }

        /// <summary>
        /// Handles everything that changed since the last call as coming from <paramref name="source"/>.
        /// True if there was something.
        /// </summary>
        public bool Sync(ChangeSource source)
        {
            // Callbacks can cause events that end up here again, their changes are already being followed
            if (IsRunning || Watched.Count == 0) return false;

            var hasChanges = false;

            foreach (var target in Targets)
            {
                if (target.Object == null) continue;

                var changes = target.TakeChanges(Watched, source);

                if (changes.Count == 0) continue;

                hasChanges = true;

                Run(target, source, () =>
                {
                    var pending = new Queue<ChangeStep>(changes.Select(change => new ChangeStep(change, null)));

                    Follow(target, pending);
                });
            }

            return hasChanges;
        }

        /// <summary>Changes every target from code as if the user did it, with undo.</summary>
        public void Edit(string name, string key, Action<UnityEngine.Object> action)
        {
            Sync(ChangeSource.External);

            foreach (var target in Targets)
            {
                if (target.Object == null) continue;

                Undo.RegisterCompleteObjectUndo(target.Object, name);
                Guard(target, key, () => action(target.Object));
                MarkChanged(target.Object);
            }

            Sync(ChangeSource.User);

            foreach (var target in Targets)
            {
                Share(target.Object);
            }
        }

        private static List<(ChangeTracker Tracker, TrackedTarget Target)> Following(UnityEngine.Object target)
        {
            var found = new List<(ChangeTracker, TrackedTarget)>();

            foreach (var tracker in Active)
            {
                var followed = tracker.Targets.Find(candidate => ReferenceEquals(candidate.Object, target));

                if (followed != null)
                {
                    found.Add((tracker, followed));
                }
            }

            return found;
        }

        /// <summary>These changes were handled here, so nobody else should report them again.</summary>
        private static void Share(UnityEngine.Object target)
        {
            if (target == null) return;

            foreach (var (tracker, followed) in Following(target))
            {
                followed.Take(tracker.Watched);
                tracker.CallbacksRan?.Invoke();
            }
        }

        public void NotifyHierarchy(HierarchyChange change)
        {
            var target = Targets[0];

            // An open inspector may still have to report something older
            foreach (var (tracker, _) in Following(target.Object))
            {
                tracker.Sync(ChangeSource.External);
            }

            if (target.Object == null) return;

            target.Take(Watched);

            Run(target, ChangeSource.External, () =>
            {
                foreach (var (ownerPath, method) in HierarchyCallbacks)
                {
                    var owner = ownerPath is null ? target.Object : ownerPath.GetValue(target.Object);

                    if (owner is null) continue;

                    Guard(target, ownerPath is null ? method.Name : $"{ownerPath.Path}.{method.Name}", () =>
                    {
                        if (method.GetParameters().Length == 0)
                        {
                            Callback.Call(method, owner);
                        }
                        else
                        {
                            Callback.Call(method, owner, change);
                        }
                    });

                    ownerPath?.StoreCopy(target.Object, owner);

                    Follow(target, new Queue<ChangeStep>(target.TakeChanges(Watched, ChangeSource.Callback).Select(memberChange => new ChangeStep(memberChange, null))));
                }
            });
        }

        private void Run(TrackedTarget target, ChangeSource source, Action action)
        {
            var isUserAction = source == ChangeSource.User;
            string before = null;

            if (isUserAction)
            {
                Undo.RegisterCompleteObjectUndo(target.Object, "Inspector change");
            }
            else
            {
                // Recording here would delete the redo history, or add undo steps the user never made
                before = EditorJsonUtility.ToJson(target.Object);
            }

            IsRunning = true;

            try
            {
                action();
            }
            finally
            {
                IsRunning = false;
            }

            if (target.Object == null) return;

            if (isUserAction || before != EditorJsonUtility.ToJson(target.Object))
            {
                MarkChanged(target.Object);
            }

            Share(target.Object);
        }

        /// <summary>Runs callbacks, then the callbacks of whatever they changed, until nothing changes.</summary>
        private void Follow(TrackedTarget target, Queue<ChangeStep> pending)
        {
            var count = 0;

            while (pending.Count > 0)
            {
                var step = pending.Dequeue();
                var path = step.Change.Path;
                var callback = SelectCallback(path.Member, step.Change.Info.Source);

                if (callback is null) continue;

                if (step.IsLoop())
                {
                    Debug.LogWarning($"[UnnamedUiToolkit] Callback loop stopped on '{target.Object.name}': {step.Describe()}", target.Object);
                    continue;
                }

                if (++count > MaxCallbacksPerChange)
                {
                    Debug.LogWarning($"[UnnamedUiToolkit] Stopped after {MaxCallbacksPerChange} callbacks on '{target.Object.name}'. Last one: {step.Describe()}", target.Object);
                    return;
                }

                var owner = path.GetOwner(target.Object);

                if (owner is null) continue;

                Guard(target, path.Path, () => callback.Invoke(owner, step.Change.Info));

                if (target.Object == null) return;

                path.StoreOwner(target.Object, owner);

                foreach (var change in target.TakeChanges(Watched, ChangeSource.Callback))
                {
                    // Correcting its own value, for example to clamp it, is not a loop
                    if (change.Path == path) continue;

                    pending.Enqueue(new ChangeStep(change, step));
                }
            }
        }

        private static Callback SelectCallback(MemberModel member, ChangeSource source)
        {
            var isExternal = source is ChangeSource.Undo or ChangeSource.External;

            if (isExternal) return member.OnExternalChange;

            return member.OnChange;
        }

        private void Guard(TrackedTarget target, string key, Action action)
        {
            Exception error = null;

            try
            {
                action();
            }
            catch (ExitGUIException)
            {
                throw;
            }
            catch (Exception e)
            {
                error = e;
                WasRefused = true;
                LogCallbackMessage(target.Object, key, e);
            }

            foreach (var (tracker, _) in Following(target.Object))
            {
                tracker.CallbackFinished?.Invoke(key, error);
            }
        }

        private static void LogCallbackMessage(UnityEngine.Object target, string key, Exception error)
        {
            var level = error is CallbackException callbackError ? callbackError.Level : MessageLevel.Error;
            var message = $"[UnnamedUiToolkit] '{key}': {error.Message}";

            switch (level)
            {
                case MessageLevel.Info:
                    Debug.Log(message, target);
                    break;
                case MessageLevel.Warning:
                    Debug.LogWarning(message, target);
                    break;
                default:
                    Debug.LogException(error, target);
                    break;
            }
        }

        private static void MarkChanged(UnityEngine.Object target)
        {
            if (target == null) return;

            EditorUtility.SetDirty(target);

            if (PrefabUtility.IsPartOfPrefabInstance(target))
            {
                PrefabUtility.RecordPrefabInstancePropertyModifications(target);
            }
        }
    }
}
