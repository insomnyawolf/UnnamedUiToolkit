namespace UnnamedUiToolkit
{
    public enum ChangeSource
    {
        /// <summary>Edited in the inspector, or changed by a button.</summary>
        User,
        /// <summary>Changed by another callback.</summary>
        Callback,
        /// <summary>Undo or redo.</summary>
        Undo,
        /// <summary>Changed by anything else.</summary>
        External,
    }

    public readonly struct MemberChange
    {
        /// <summary>Path from the inspected object, for example "Settings.Speed".</summary>
        public string Path { get; }
        /// <summary>For classes and lists changed in place this is the same reference as NewValue.</summary>
        public object OldValue { get; }
        public object NewValue { get; }
        public ChangeSource Source { get; }

        public MemberChange(string path, object oldValue, object newValue, ChangeSource source)
        {
            Path = path;
            OldValue = oldValue;
            NewValue = newValue;
            Source = source;
        }
    }
}
