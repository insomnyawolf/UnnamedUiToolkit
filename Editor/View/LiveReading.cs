using System;
using System.Reflection;
using UnityEngine;
using UnityEngine.UIElements;

namespace UnnamedUiToolkit
{
    /// <summary>Reads something from the code of the user again and again while an element is visible.</summary>
    internal static class LiveReading
    {
        private const long RefreshMilliseconds = 200;

        /// <param name="showError">Gets the message when reading throws. It also goes to the console, but only once.</param>
        public static void Start(VisualElement element, DrawContext context, Action read, Action<string> showError)
        {
            string lastError = null;

            Refresh();
            element.schedule.Execute(Refresh).Every(RefreshMilliseconds);

            void Refresh()
            {
                // It was deleted while its inspector is still open
                if (context.Target == null) return;

                try
                {
                    read();
                    lastError = null;
                }
                catch (Exception e)
                {
                    var error = e is TargetInvocationException { InnerException: not null } ? e.InnerException : e;

                    if (lastError != error.Message)
                    {
                        Debug.LogException(error, context.Target);
                    }

                    lastError = error.Message;
                    showError(error.Message);
                }
            }
        }
    }
}
