namespace UnnamedUiToolkit
{
    /// <summary>What a member had at some point, to find out later if it changed.</summary>
    internal readonly struct MemberState
    {
        public readonly object Value;

        // Only for serialized members
        private readonly uint? SerializedHash;

        public MemberState(object value, uint? serializedHash)
        {
            Value = value;
            SerializedHash = serializedHash;
        }

        public bool IsSameAs(MemberState other)
        {
            var areSerialized = SerializedHash.HasValue && other.SerializedHash.HasValue;

            // The hash notices changes inside lists and classes, where the reference stays the same.
            // It also ignores that Unity replaces null strings and lists with empty ones when it serializes them.
            if (areSerialized) return SerializedHash.Value == other.SerializedHash.Value;

            return Equals(Value, other.Value);
        }
    }
}
