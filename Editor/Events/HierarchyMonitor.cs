using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace UnnamedUiToolkit
{
    /// <summary>
    /// Runs [OnHierarchyChange] for every loaded component in edit mode, whether or not it is being inspected.
    /// Objects seen for the first time are only remembered, there is nothing to compare them with.
    /// </summary>
    internal static class HierarchyMonitor
    {
        // Callbacks can change the hierarchy of other objects that also have callbacks
        private const int MaxRounds = 10;

        private static Dictionary<Component, HierarchySnapshot> Known = new();
        private static Type[] Types;
        private static bool IsChecking;

        [InitializeOnLoadMethod]
        private static void Initialize()
        {
            EditorApplication.hierarchyChanged += Check;
            EditorApplication.playModeStateChanged += state =>
            {
                // Play mode replaces the objects
                Known.Clear();

                if (state == PlayModeStateChange.EnteredEditMode)
                {
                    Check();
                }
            };

            // Scenes may not be loaded yet
            EditorApplication.delayCall += Check;
        }

        private static void Check()
        {
            if (IsChecking || EditorApplication.isPlayingOrWillChangePlaymode || BuildPipeline.isBuildingPlayer) return;

            Types ??= TypeCache.GetTypesDerivedFrom<MonoBehaviour>()
                .Where(type => !type.IsAbstract && !type.ContainsGenericParameters && TypeModel.IsRootTarget(type) && ChangeTracker.HasHierarchyCallbacks(type))
                .ToArray();

            if (Types.Length == 0) return;

            IsChecking = true;

            try
            {
                Component last = null;

                for (var round = 0; round < MaxRounds; round++)
                {
                    var changed = CheckOnce();

                    if (changed == null) return;

                    last = changed;
                }

                Debug.LogWarning($"[UnnamedUiToolkit] Hierarchy callbacks keep triggering each other, stopped after {MaxRounds} rounds. Last one: '{last}'", last);

                // Accept the current state, or it would start again on the next change
                Known = Find().ToDictionary(component => component, component => new HierarchySnapshot(component.gameObject));
            }
            finally
            {
                IsChecking = false;
            }
        }

        /// <summary>Returns the last component that was notified, or null when nothing changed.</summary>
        private static Component CheckOnce()
        {
            Component notified = null;
            var next = new Dictionary<Component, HierarchySnapshot>();

            foreach (var component in Find())
            {
                // Destroyed by a previous callback
                if (component == null) continue;

                var current = new HierarchySnapshot(component.gameObject);

                if (Known.TryGetValue(component, out var old))
                {
                    var change = current.CompareTo(old);

                    if (change.Kind != HierarchyChangeKind.None)
                    {
                        notified = component;

                        using (var tracker = new ChangeTracker(new UnityEngine.Object[] { component }))
                        {
                            tracker.NotifyHierarchy(change);
                        }

                        if (component == null) continue;

                        // What a callback does to its own hierarchy must not call it again
                        current = new HierarchySnapshot(component.gameObject);
                    }
                }

                next[component] = current;
            }

            Known = next;

            return notified;
        }

        private static List<Component> Find()
        {
            var found = new HashSet<Component>();

            foreach (var type in Types)
            {
                // Also finds inactive objects and the ones in prefab mode
                foreach (Component component in Resources.FindObjectsOfTypeAll(type))
                {
                    if (IsEditable(component.gameObject))
                    {
                        found.Add(component);
                    }
                }
            }

            return found.ToList();
        }

        private static bool IsEditable(GameObject gameObject)
        {
            if (EditorUtility.IsPersistent(gameObject) || !gameObject.scene.IsValid()) return false;

            // Thumbnails and previews use hidden scenes, and prefab mode too
            return !EditorSceneManager.IsPreviewSceneObject(gameObject) || PrefabStageUtility.GetPrefabStage(gameObject) != null;
        }
    }
}
