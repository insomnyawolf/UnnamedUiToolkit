using System.Collections.Generic;
using UnityEngine;
using UnnamedUiToolkit;

/// <summary>
/// Uses every attribute of the toolkit, and explains in the inspector how to test each one by hand.
/// The automatic tests are in Tests~.
/// </summary>
[UnnamedUiToolkit]
[SampleHeader("Inso Test", Description = "An example of everything, with the steps to test it", Version = "0.1")]
[Message("This is a [Message]. It never changes.")]
[HowToTest("What happens is written in Last Event and in the console. Also try undo and redo, selecting two objects at once, and a prefab.")]
[DisallowMultipleComponent]
internal class InsoTestL0 : MonoBehaviour
{
    // Not serialized on purpose: reporting an event must not change the scene, and undo must not erase it
    private int EventCount;

    [Order(-1)]
    [ReadOnly]
    public string LastEvent { get; private set; } = "Nothing yet";

    #region Change events

    [Title("Change events")]
    [HowToTest("Type a number: reports the old and the new value on every key.")]
    [OnChange(nameof(SpeedChanged))]
    public float Speed;

    [HowToTest("Type a text: reports nothing until you press enter or leave the field.")]
    [OnChangeDelayed(nameof(NicknameChanged))]
    public string Nickname;

    [HowToTest("Write 500: it is corrected to 100, without a loop warning.")]
    [OnChange(nameof(PercentageChanged))]
    public int Percentage;

    [HowToTest("Change Width: Height becomes the double, and that updates Area. One Ctrl+Z reverts all of them.")]
    [OnChange(nameof(WidthChanged))]
    public int Width;

    [OnChange(nameof(HeightChanged))]
    public int Height;

    [ReadOnly]
    [OnChange(nameof(AreaChanged))]
    public int Area;

    [HowToTest("Write 5 in Loop First: they end as 7 and 6, and the console warns about the loop.")]
    [OnChange(nameof(LoopFirstChanged))]
    public int LoopFirst;

    [OnChange(nameof(LoopSecondChanged))]
    public int LoopSecond;

    [HowToTest("Edit it: reported as User. Then use Ctrl+Z, or 'Change External Value' in the component menu: reported as Undo and External.")]
    [OnChange(nameof(ExternalValueChanged))]
    [OnExternalChange(nameof(ExternalValueChanged))]
    public int ExternalValue;

    private void SpeedChanged(float oldValue, float newValue)
    {
        Report($"Speed changed from {oldValue} to {newValue}");
    }

    private void NicknameChanged(string newValue)
    {
        Report($"Nickname is now '{newValue}'");
    }

    private void PercentageChanged()
    {
        Percentage = Mathf.Clamp(Percentage, 0, 100);

        Report($"Percentage is now {Percentage}");
    }

    private void WidthChanged()
    {
        Height = Width * 2;
        Area = Width * Height;
    }

    private void HeightChanged()
    {
        Area = Width * Height;
    }

    private void AreaChanged()
    {
        Report($"Area is now {Area}");
    }

    private void LoopFirstChanged()
    {
        LoopSecond = LoopFirst + 1;
    }

    private void LoopSecondChanged()
    {
        LoopFirst = LoopSecond + 1;
    }

    private void ExternalValueChanged(MemberChange change)
    {
        Report($"{change.Path} changed from {change.OldValue} to {change.NewValue} by {change.Source}");
    }

    [ContextMenu("Change External Value")]
    private void ChangeExternalValue()
    {
        ExternalValue += 10;
    }

    #endregion

    #region Hierarchy events

    [Title("Hierarchy events")]
    [HowToTest("Rename, move or disable this object or one of its parents, or add a child. It also works while something else is selected.")]
    [ReadOnly]
    public string LastHierarchyChange { get; private set; } = "Nothing yet";

    [OnHierarchyChange]
    private void HierarchyChanged(HierarchyChange change)
    {
        LastHierarchyChange = $"{change.Kind} on '{change.Changed.name}'";

        Report($"Hierarchy: {LastHierarchyChange}");
    }

    #endregion

    #region Buttons

    [Title("Buttons")]
    [HowToTest("Adds one to Width, and its events run as if you had edited it. Buttons can have a tooltip too.")]
    [Tooltip("Width + 1")]
    [Button]
    private void IncreaseWidth()
    {
        Width++;
    }

    [HowToTest("There is a hidden value that you can't see, but its event is reported.")]
    [DisplayName("Change the [Hide] value")]
    [Button]
    private void ChangeHiddenValue()
    {
        HiddenValue++;
    }

    #endregion

    #region What is shown

    [Hide]
    [OnChange(nameof(HiddenValueChanged))]
    public int HiddenValue;

    [Skip]
    public int SkippedValue;

    [Title("What is shown")]
    [HowToTest("The label is not the name of the field. Hover over it to see a tooltip.")]
    [Tooltip("This field is called NameThatNobodySees")]
    [DisplayName("A better name")]
    public int NameThatNobodySees;

    [ReadOnly]
    public string ReadOnlyText = "Only code can change this";

    [HowToTest("Not serialized: it works like the others, but it is lost when scripts reload.")]
    [OnChange(nameof(RuntimeValueChanged))]
    public int RuntimeValue { get; set; }

    [HowToTest("A property without setter, always the double of Runtime Value. It has a tooltip even though Unity doesn't serialize it.")]
    [Tooltip("Runtime Value x 2")]
    [Show]
    public int ComputedValue => RuntimeValue * 2;

    private void HiddenValueChanged(int newValue)
    {
        Report($"The hidden value is now {newValue}");
    }

    [HowToTest("The same as Strength, but not serialized. The number can be written too.")]
    [Percentage(0.5f, 2)]
    public float RuntimeStrength { get; set; } = 1;

    private void RuntimeValueChanged(int newValue)
    {
        Report($"Runtime Value is now {newValue}");
    }

    #endregion

    #region Conditions

    [Title("Conditions")]
    [HowToTest("Turn it on: the details appear. They keep their values when you hide them.")]
    public bool ShowDetails;

    [ShowIf(nameof(ShowDetails))]
    public TestDetails Details = new TestDetails();

    [HowToTest("Disabled until Nickname, near the top, has a text.")]
    [EnableIf(nameof(HasNickname))]
    [Button]
    private void SayHello()
    {
        Report($"Hello {Nickname}");
    }

    private bool HasNickname()
    {
        return !string.IsNullOrEmpty(Nickname);
    }

    #endregion

    #region Nested objects

    [Title("Nested objects")]
    public TestSettings Settings = new TestSettings();

    [HowToTest("The same class with Unity's drawer: without buttons, and Counter can be edited.")]
    [DefaultSerializer]
    public TestSettings SettingsWithDefaultDrawer = new TestSettings();

    [HowToTest("A nested object without a foldout. Its events and undo work the same.")]
    [Inline]
    public TestRange InlineRange = new TestRange();

    [HowToTest("Open it: it stays empty until you press Create, and so does the one inside. Label Length follows Label.")]
    [Show]
    public TestNode RuntimeNode { get; set; }

    #endregion

    #region Messages

    [Title("Messages")]
    [HowToTest("Write more than 100: a warning appears above it. It goes away with a smaller number.")]
    [LiveMessage(nameof(CheckWeight), MessageLevel.Warning)]
    public int Weight;

    private string CheckWeight() => Weight > 100 ? $"{Weight} is too heavy." : null;

    #endregion

    #region Options

    [Title("Options")]
    [HowToTest("Choose one. Then remove it from Fruits below: it says that it is missing.")]
    [Options(nameof(Fruits))]
    public string Fruit = "Apple";

    [HowToTest("The same with a search field. Write a part of the name to filter it.")]
    [SearchableOptions(nameof(FindBones))]
    public string Bone;

    [HowToTest("Press the button: a search from our own drawer. Hips and Head are first and green. Write \"left arm\", or use the arrow keys and Enter. Escape changes nothing.")]
    [BonePicker]
    public string PickedBone;

    public List<string> Fruits = new List<string> { "Apple", "Banana", "Cherry" };

    private string[] FindBones() => System.Enum.GetNames(typeof(HumanBodyBones));

    #endregion

    #region Unity features

    [Title("Unity features")]
    [HowToTest("Unity's own attributes and drawers, they should look as always.")]
    [Range(0, 10)]
    public float Slider = 5;

    [HowToTest("Shows 100%, but the value that is saved is 1. Drag it, and write a number above 200: it stops there.")]
    [Percentage(0.5f, 2)]
    public float Strength = 1;

    [HowToTest("The same on a double. Right click the label: Unity's menu is there. On a prefab, a change is marked as always.")]
    [Percentage(0.5f, 2)]
    public double PreciseStrength = 1;

    [TextArea]
    public string LongText;

    public Vector3 Position;

    public Gradient Colors = new Gradient();

    public TestModes Modes;

    [HowToTest("Add, remove, reorder and edit: every change is reported once.")]
    [OnChange(nameof(NumbersChanged))]
    public List<int> Numbers = new List<int>();

    private void NumbersChanged()
    {
        var allNumbers = string.Join(", ", Numbers);

        Report($"Numbers: {allNumbers}");
    }

    #endregion

    #region Mistakes

    [Title("Mistakes")]
    [HowToTest("Open it: the errors are expected.")]
    [Show]
    private TestMistakes Mistakes = new TestMistakes();

    #endregion

    #region Groups

    // At the end because a group contains everything until the next one
    [Title("Groups")]
    [HowToTest("Turn it on: a group appears. It is hidden while everything inside is hidden.")]
    public bool ShowGroup;

    [Group("Sometimes empty")]
    [ShowIf(nameof(ShowGroup))]
    public int OnlyValueInside;

    [Group("Advanced", IsFoldable = true)]
    [HowToTest("This group starts closed, and stays as you left it when you select something else.")]
    public int RarelyNeeded;

    #endregion

    private void Report(string message)
    {
        EventCount++;
        LastEvent = $"{EventCount}. {message}";

        Debug.Log(LastEvent, this);
    }
}
