#if !UNITY_6000_0_OR_NEWER
using UnityEngine.UIElements;

// Unity 2022 has no custom bindings. These have the same names as the ones in Unity 6,
// so the rest of the code is the same for both. Only what the toolkit uses is here
namespace UnnamedUiToolkit
{
    internal enum BindingUpdateTrigger
    {
        EveryUpdate,
    }

    internal enum BindingStatus
    {
        Success,
    }

    internal readonly struct BindingContext
    {
    }

    internal readonly struct BindingResult
    {
        public BindingResult(BindingStatus status)
        {
        }
    }

    internal readonly struct BindingId
    {
        public BindingId(string path)
        {
        }
    }

    internal abstract class CustomBinding
    {
        protected BindingUpdateTrigger updateTrigger { get; set; }

        protected abstract BindingResult Update(in BindingContext context);

        internal void RunUpdate() => Update(new BindingContext());
    }

    internal static class CustomBindingExtensions
    {
        // An interval of 0 runs on every update
        private const long EveryUpdateMilliseconds = 0;

        /// <summary>Unlike in Unity 6, using the same id again doesn't replace the old binding.</summary>
        public static void SetBinding(this VisualElement element, BindingId id, CustomBinding binding)
        {
            element.schedule.Execute(binding.RunUpdate).Every(EveryUpdateMilliseconds);
        }
    }
}
#endif
