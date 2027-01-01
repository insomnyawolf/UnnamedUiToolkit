#if !UNITY_6000_0_OR_NEWER
using System;
using UnityEngine;
#endif
using UnityEngine.UIElements;

namespace UnnamedUiToolkit
{
    /// <summary>
    /// Gives Unity 2022 the event methods that a VisualElement already has in Unity 6, where this adds nothing.
    /// </summary>
    public abstract class EventHandlingElement : VisualElement
    {
#if !UNITY_6000_0_OR_NEWER
        internal EventHandlingElement()
        {
            ListenToActions();
            ListenToChanges();
        }

        protected virtual void HandleEventTrickleDown(EventBase evt)
        {
        }

        protected virtual void HandleEventBubbleUp(EventBase evt)
        {
        }

        // The same events as ToolkitView.IsInput
        private void ListenToActions()
        {
            Listen<PointerMoveEvent>();
            Listen<PointerDownEvent>();
            Listen<PointerUpEvent>();
            Listen<ClickEvent>();
            Listen<KeyDownEvent>();
            Listen<DragPerformEvent>();
            Listen<IMGUIEvent>();
            Listen<ExecuteCommandEvent>();
            Listen<NavigationSubmitEvent>();
        }

        // Every type needs its own callback. A control with another type still works,
        // but a change that comes late can be seen as an external one
        private void ListenToChanges()
        {
            Listen<ChangeEvent<bool>>();
            Listen<ChangeEvent<int>>();
            Listen<ChangeEvent<uint>>();
            Listen<ChangeEvent<long>>();
            Listen<ChangeEvent<ulong>>();
            Listen<ChangeEvent<float>>();
            Listen<ChangeEvent<double>>();
            Listen<ChangeEvent<string>>();
            Listen<ChangeEvent<Enum>>();
            Listen<ChangeEvent<UnityEngine.Object>>();
            Listen<ChangeEvent<Color>>();
            Listen<ChangeEvent<Vector2>>();
            Listen<ChangeEvent<Vector3>>();
            Listen<ChangeEvent<Vector4>>();
            Listen<ChangeEvent<Vector2Int>>();
            Listen<ChangeEvent<Vector3Int>>();
            Listen<ChangeEvent<Rect>>();
            Listen<ChangeEvent<RectInt>>();
            Listen<ChangeEvent<Bounds>>();
            Listen<ChangeEvent<BoundsInt>>();
            Listen<ChangeEvent<Hash128>>();
            Listen<ChangeEvent<Gradient>>();
            Listen<ChangeEvent<AnimationCurve>>();
        }

        private void Listen<TEvent>() where TEvent : EventBase<TEvent>, new()
        {
            RegisterCallback<TEvent>(HandleEventTrickleDown, TrickleDown.TrickleDown);
            RegisterCallback<TEvent>(HandleEventBubbleUp);
        }
#endif
    }
}
