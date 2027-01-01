using System;
using System.Collections.Generic;
using UnityEngine;

namespace UnnamedUiToolkit.Tests
{
    [Serializable]
    public class Nested
    {
        [OnChange(nameof(SourceChanged))] public int Source;
        public int Counter;
        public string Text = "a";
        public int Plain;
        private void SourceChanged() => Counter++;
        [Button] private void SetPlain() => Plain = 42;
    }

    [Serializable]
    public struct NestedStruct
    {
        [OnChange(nameof(Changed))] public int Source;
        public int Counter;

        [Show]
        public int Double
        {
            get => Source * 2;
            set => Source = value / 2;
        }

        [Show] public int Triple => Source * 3;

        private void Changed() => Counter++;
    }

    public class RuntimeNode
    {
        [Show] public int Value;
        [Show] public RuntimeNode Next;
        [Show] public string Title { get; set; }
        [Show] public int TitleLength => Title?.Length ?? 0;
    }

    [AddComponentMenu("")]
    public class TestBase : MonoBehaviour
    {
        [SerializeField] private int BasePrivate;
    }

    [UnnamedUiToolkit]
    [AddComponentMenu("")]
    public class TestComponent : TestBase
    {
        public List<string> Log = new();

        public Nested Nested = new();
        public NestedStruct Struct;
        public Vector3 Plain;
        public List<Vector2> Points = new();

        [OnChange(nameof(PairChanged))] public int Pair;
        private void PairChanged(int old, int now) => Log.Add($"pair {old}>{now}");

        [OnChange(nameof(ListChanged))] public List<int> Numbers = new();
        private void ListChanged() => Log.Add("list");

        [OnChange(nameof(TextChanged))] public string Title = "";
        private void TextChanged(string now) => Log.Add("text " + now);

        // A -> B -> C
        [OnChange(nameof(AChanged))] public int A;
        [OnChange(nameof(BChanged))] public int B;
        [Hide, OnChange(nameof(CChanged))] public int C;
        private void AChanged() => B = A + 1;
        private void BChanged() => C = B + 1;
        private void CChanged(MemberChange change) => Log.Add($"c {change.NewValue} {change.Source}");

        [OnChange(nameof(LoopXChanged))] public int LoopX;
        [OnChange(nameof(LoopYChanged))] public int LoopY;
        private void LoopXChanged() => LoopY++;
        private void LoopYChanged() => LoopX++;

        // Without a value on purpose, Unity replaces them with empty ones
        [OnChange(nameof(NullValueChanged))]
        public string NullText;

        [OnChange(nameof(NullValueChanged))]
        public List<int> NullList;

        private void NullValueChanged() => Log.Add("null value");

        [OnChangeDelayed(nameof(DelayedTextChanged))]
        public string DelayedText = "";

        private void DelayedTextChanged(string newValue) => Log.Add("delayed " + newValue);

        [OnChange(nameof(ClampChanged))] public int Clamped;
        private void ClampChanged() { Clamped = Mathf.Min(Clamped, 10); Log.Add("clamp"); }

        [OnChange(nameof(RefuseBig))] public int Small;
        private void RefuseBig(int oldValue, int newValue)
        {
            if (newValue <= 10) return;

            Small = oldValue;
            throw new InvalidOperationException("too big");
        }

        [OnChange(nameof(ThrowLevel))] public int Level;
        private void ThrowLevel() => throw new CallbackException("message", (MessageLevel)Level);

        [OnChange(nameof(Throw))] public int Throws;
        private void Throw() => throw new InvalidOperationException("boom");

        [OnChange(nameof(UserEdit)), OnExternalChange(nameof(External))] public int Tracked;
        private void UserEdit() => Log.Add("user");
        private void External(MemberChange change) => Log.Add($"{change.Source} {change.OldValue}>{change.NewValue}");

        [Show, OnChange(nameof(RuntimeChanged))] public int Runtime { get; set; }
        private void RuntimeChanged(int now) => Log.Add("runtime " + now);

        [ReadOnly] public int Locked;
        [Show] public int Computed => Locked * 2;
        [Show] public RuntimeNode Node;
        [Show] public RuntimeNode NodeProperty { get; set; }
        [Show] public HostileSample Hostile = new();

        [Button] private void SetA() => A = 100;

        [OnHierarchyChange]
        private void HierarchyChanged(HierarchyChange c)
        {
            if (EditOnHierarchyChange)
            {
                C++;
                Tracked++;
            }

            Log.Add($"{c.Kind} {(c.Changed == null ? "null" : c.Changed.name)}");
        }

        [NonSerialized] public bool EditOnHierarchyChange;
    }

    /// <summary>Changes the hierarchy of another one.</summary>
    [UnnamedUiToolkit]
    [AddComponentMenu("")]
    public class HierarchyPingPong : MonoBehaviour
    {
        public HierarchyPingPong Other;
        public int Count;

        [OnHierarchyChange]
        private void Changed()
        {
            Count++;
            if (Other != null)
            {
                Other.name += "x";
            }
        }
    }

    public class BadgeAttribute : Attribute
    {
        public string Text { get; }
        public bool Throws { get; set; }
        public BadgeAttribute(string text) => Text = text;
    }

    [Serializable]
    public class BadgeOnly
    {
        [Badge("inner")] public int Value;
    }

    [UnnamedUiToolkit]
    [Badge("class")]
    [Tooltip("tip class")]
    [AddComponentMenu("")]
    public class DecoratedComponent : MonoBehaviour
    {
        [Tooltip("tip field")]
        [Header("field")] public int Field;
        [Tooltip("tip auto")]
#if UNITY_6000_0_OR_NEWER
        [Header("auto")]
#else
        [field: Header("auto")]
#endif
        [field: SerializeField] public int Auto { get; set; }
        [Tooltip("tip computed")]
#if UNITY_6000_0_OR_NEWER
        [Header("computed")]
#else
        [Title("computed")]
#endif
        [Show] public int Computed => 1;
        [Header("runtime"), Show] public RuntimeNode Runtime;
        [Tooltip("tip nested")]
        [Header("nested")] public Nested Nested = new();
        [Tooltip("tip button")]
        [Title("button"), Button] private void Go() { }
        [Space(33), Show] private int Spaced;
        [Badge("custom")] public int Custom = 7;
        [Badge("broken", Throws = true)] public int Broken;
        public BadgeOnly Inner = new();
    }

    [Serializable]
    public class ConditionInner
    {
        public bool InnerFlag;
        [ShowIf(nameof(InnerFlag))] public int InnerValue;
    }

    [UnnamedUiToolkit]
    [AddComponentMenu("")]
    public class ConditionComponent : MonoBehaviour
    {
        public bool Flag;
        public float Number;
        public HumanBodyBones Bone;

        [Title("conditional title")]
        [ShowIf(nameof(Flag))] public int WhenOn;
        [ShowIf(nameof(Flag), false)] public int WhenOff;
        [ShowIf(nameof(Bone), HumanBodyBones.Head)] public int WhenHead;
        [ShowIf(nameof(Number), 5)] public int WhenFive;
        [ShowIf(nameof(Flag))] public ConditionInner WholeObject = new();
        public ConditionInner Inner = new();
        [ShowIf(nameof(Flag))] public int Runtime { get; set; }

        [ShowIf(nameof(IsBig)), Button] private void Go() { }
        private bool IsBig() => Number > 10;

        [EnableIf(nameof(Flag))] public int Editable;
        [ShowIf(nameof(Flag)), EnableIf(nameof(IsBig))] public int Both;
        [EnableIf(nameof(Flag)), ReadOnly] public int AlwaysLocked;

        [Hide] public int Hidden;
        [ShowIf(false)] public int NeverShown;
        [ShowIf(true)] public int AlwaysShown;

        [ShowIf("Typo")] public int WithTypo;
        [ShowIf(nameof(Number))] public int NotABool;
    }

    /// <summary>Without toolkit attributes, so normally Unity draws it.</summary>
    [Serializable]
    public class InlinePlain
    {
        public int PlainValue;
    }

    public class InlineLoop
    {
        [Show] public int LoopValue;
        [Inline] public InlineLoop Again;
    }

    [UnnamedUiToolkit]
    [AddComponentMenu("")]
    public class InlineComponent : MonoBehaviour
    {
        public bool Flag;

        [Inline] public InlinePlain Plain = new();
        [Inline] public NestedStruct Struct;
        [Inline] public RuntimeNode Runtime { get; set; }
        [Inline, ShowIf(nameof(Flag))] public InlinePlain Conditional = new();
        [Inline] public InlineLoop Loop { get; set; } = new() { Again = new() };
        [Inline] public int NotNested;
    }

    public class OrderSample
    {
        public int first;
        [Show] public int Second { get; set; }
        [Button] public void Third() { }
        [Show] public int Fourth => 4;
        [OnChange(nameof(Third))] public int fifth;
        [Order(-1)] public int Zero;
    }

    /// <summary>Everything that used to break the inspector.</summary>
    public class HostileSample
    {
        public Dictionary<string, int> Ignored = new();
        [Show] public Dictionary<string, int> Dictionary = new();
        [Show] public HostileSample Self;
        [Show] public Action Delegate;
        [Show] public int SetOnly { set { } }
        [OnChange("Typo")] public int BadCallback;
        [Button] public void WithParameter(int value) { }
        private readonly List<int> Private = new();
    }

    [Serializable]
    public class GroupedValues
    {
        [Group("Nested group")] public int Inside;
    }

    public class WarningGroupAttribute : GroupAttribute
    {
        public WarningGroupAttribute([System.Runtime.CompilerServices.CallerLineNumber] int line = 0) : base("Warning", line)
        {
            Tooltip = "careful";
            Accent = "#FF0000";
        }
    }

    [UnnamedUiToolkit]
    [AddComponentMenu("")]
    public class GroupedComponent : MonoBehaviour
    {
        public int Outside;
        [Group("First")] public int A;
        [Description("about b")] public int B;
        [Button] private void Press() { }
        [WarningGroup][field: SerializeField] public bool C { get; set; }
        public GroupedValues Values = new();
        [Group("Broken", Accent = "nope")] public int D;
    }
}
