using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace UnnamedUiToolkit
{
    /// <summary>Lets UI Toolkit refresh something that can't be bound to a SerializedProperty.</summary>
    internal sealed class RuntimeBinding : CustomBinding
    {
        private readonly Action Refresh;
        private string LastError;

        private RuntimeBinding(Action refresh)
        {
            Refresh = refresh;
            updateTrigger = BindingUpdateTrigger.EveryUpdate;
        }

        public static void Attach(VisualElement element, Action refresh, string bindingName = "Value")
        {
            element.SetBinding(new BindingId($"UnnamedUiToolkit{bindingName}"), new RuntimeBinding(refresh));
            refresh();
        }

        protected override BindingResult Update(in BindingContext context)
        {
            try
            {
                Refresh();
                LastError = null;
            }
            catch (Exception e)
            {
                // This runs on every update, so don't repeat it
                if (LastError != e.Message)
                {
                    Debug.LogException(e);
                }

                LastError = e.Message;
            }

            return new BindingResult(BindingStatus.Success);
        }
    }
}
