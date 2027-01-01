using System;

namespace UnnamedUiToolkit
{
    public enum MessageLevel
    {
        Info,
        Warning,
        Error,
    }

    /// <summary>
    /// Throw it from a callback, a button or a setter to show a message next to the field.
    /// The level decides how it looks there and in the console. Any other exception is an error.
    /// </summary>
    public class CallbackException : Exception
    {
        public MessageLevel Level { get; }

        public CallbackException(string message, MessageLevel level = MessageLevel.Error) : base(message)
        {
            Level = level;
        }
    }
}
