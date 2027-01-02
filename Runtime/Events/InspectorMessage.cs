namespace UnnamedUiToolkit
{
    /// <summary>What [LiveMessage] shows.</summary>
    public readonly struct InspectorMessage
    {
        public string Text { get; }
        public MessageLevel Level { get; }

        public InspectorMessage(string text, MessageLevel level = MessageLevel.Info)
        {
            Text = text;
            Level = level;
        }
    }
}
