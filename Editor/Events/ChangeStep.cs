using System.Collections.Generic;

namespace UnnamedUiToolkit
{
    internal readonly struct TrackedChange
    {
        public readonly MemberPath Path;
        public readonly MemberChange Info;

        public TrackedChange(MemberPath path, MemberChange info)
        {
            Path = path;
            Info = info;
        }
    }

    /// <summary>A change and the one that caused it.</summary>
    internal sealed class ChangeStep
    {
        public readonly TrackedChange Change;
        private readonly ChangeStep Cause;

        public ChangeStep(TrackedChange change, ChangeStep cause)
        {
            Change = change;
            Cause = cause;
        }

        public bool IsLoop()
        {
            for (var step = Cause; step != null; step = step.Cause)
            {
                if (step.Change.Path == Change.Path) return true;
            }

            return false;
        }

        public string Describe()
        {
            var names = new Stack<string>();

            for (var step = this; step != null; step = step.Cause)
            {
                names.Push(step.Change.Path.Path);
            }

            return string.Join(" -> ", names);
        }
    }
}
