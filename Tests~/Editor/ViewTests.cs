using System.Collections;
using System.Linq;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace UnnamedUiToolkit.Tests
{
    public class ViewTests
    {
        private class Window : EditorWindow { }

        private GameObject Object;
        private TestComponent Target;
        private Window Host;
        private ToolkitView View;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            Object = new GameObject("Self");
            Target = Object.AddComponent<TestComponent>();
            Host = ScriptableObject.CreateInstance<Window>();
            Host.Show();

            yield return Show(Target);
        }

        [TearDown]
        public void TearDown()
        {
            Host.Close();
            if (Object != null)
            {
                UnityEngine.Object.DestroyImmediate(Object.transform.root.gameObject);
            }
        }

        private IEnumerator Show(params UnityEngine.Object[] targets)
        {
            View?.RemoveFromHierarchy();
            View = new ToolkitView(new SerializedObject(targets));
            Host.rootVisualElement.Add(View);

            yield return Wait();

            Undo.IncrementCurrentGroup();
        }

        private static IEnumerator Wait(double seconds = 0.35)
        {
            var end = EditorApplication.timeSinceStartup + seconds;

            while (EditorApplication.timeSinceStartup < end)
            {
                yield return null;
            }
        }

        private void Edit<TField, T>(T value, params string[] path) where TField : BaseField<T>
        {
            VisualElement current = View;

            foreach (var name in path)
            {
                current = current.Q(name);
            }

            (current as TField ?? current.Q<TField>()).value = value;
        }

        private void Click(params string[] path)
        {
            VisualElement current = View;

            foreach (var name in path)
            {
                current = current.Q(name);
            }

            using var submit = NavigationSubmitEvent.GetPooled();
            submit.target = current;
            current.SendEvent(submit);
        }

        [UnityTest]
        public IEnumerator OpeningRunsNoCallbacksAndChangesNothing()
        {
            var before = EditorJsonUtility.ToJson(Target);

            yield return Show(Target);

            Assert.IsEmpty(Target.Log);
            Assert.IsNull(Target.Node);
            Assert.AreEqual(before, EditorJsonUtility.ToJson(Target));
        }

        [UnityTest]
        public IEnumerator NestedEditsAreKept()
        {
            Edit<IntegerField, int>(5, "Nested", "Source");
            Edit<TextField, string>("z", "Nested", "Text");
            yield return Wait();

            Assert.AreEqual((5, 1, "z"), (Target.Nested.Source, Target.Nested.Counter, Target.Nested.Text));

            Click("Nested", "SetPlain");
            yield return Wait();

            Assert.AreEqual(42, Target.Nested.Plain);
        }

        [UnityTest]
        public IEnumerator NestedStructCallbacksAreWrittenBack()
        {
            Edit<IntegerField, int>(5, "Struct", "Source");
            yield return Wait();

            Assert.AreEqual((5, 1), (Target.Struct.Source, Target.Struct.Counter));
        }

        [UnityTest]
        public IEnumerator PassesOldAndNewValue()
        {
            Edit<IntegerField, int>(3, "Pair");
            Edit<TextField, string>("hi", "Title");
            yield return Wait();

            Assert.AreEqual(new[] { "pair 0>3", "text hi" }, Target.Log);
        }

        [UnityTest]
        public IEnumerator CallbacksTriggerCallbacksAndUndoTogether()
        {
            Edit<IntegerField, int>(1, "A");
            yield return Wait();

            Assert.AreEqual((1, 2, 3), (Target.A, Target.B, Target.C));
            Assert.AreEqual(new[] { "c 3 Callback" }, Target.Log);
            Assert.AreEqual(2, View.Q("B").Q<IntegerField>().value);

            Undo.PerformUndo();
            yield return Wait();

            Assert.AreEqual((0, 0, 0), (Target.A, Target.B, Target.C));

            Undo.PerformRedo();
            yield return Wait();

            Assert.AreEqual((1, 2, 3), (Target.A, Target.B, Target.C));
        }

        [UnityTest]
        public IEnumerator LoopsStopWithAWarning()
        {
            LogAssert.Expect(LogType.Warning, new Regex("LoopX -> LoopY -> LoopX"));

            Edit<IntegerField, int>(1, "LoopX");
            yield return Wait();

            Assert.AreEqual((2, 1), (Target.LoopX, Target.LoopY));
        }

        [UnityTest]
        public IEnumerator ReplacingNullWithEmptyIsNotAChange()
        {
            Target.NullText = null;
            Target.NullList = null;

            yield return Show(Target);

            Target.NullText = "";
            Target.NullList = new System.Collections.Generic.List<int>();

            Edit<IntegerField, int>(3, "Pair");
            yield return Wait();

            Assert.AreEqual(new[] { "pair 0>3" }, Target.Log);

            Edit<TextField, string>("x", "NullText");
            yield return Wait();

            Assert.AreEqual(new[] { "pair 0>3", "null value" }, Target.Log);
        }

        private IEnumerator TypeCharacter(string member, char character)
        {
            var field = View.Q(member).Q<TextField>();

            field.Focus();
            yield return Wait();

            var input = field.Q<TextElement>(className: "unity-text-element--inner-input-field-component");

            using var keyDown = KeyDownEvent.GetPooled(character, KeyCode.None, EventModifiers.None);

            keyDown.target = input;
            input.SendEvent(keyDown);

            yield return Wait();
        }

        [UnityTest]
        public IEnumerator OnChangeRunsWhileTyping()
        {
            yield return TypeCharacter("Title", 'a');

            Assert.AreEqual(new[] { "text a" }, Target.Log);
        }

        [UnityTest]
        public IEnumerator OnChangeDelayedWaitsUntilTheFieldLosesFocus()
        {
            yield return TypeCharacter("DelayedText", 'a');

            var field = View.Q("DelayedText").Q<TextField>();

            Assert.AreEqual("a", field.text);
            Assert.AreEqual("", Target.DelayedText);
            Assert.IsEmpty(Target.Log);

            field.Blur();
            yield return Wait();

            Assert.AreEqual("a", Target.DelayedText);
            Assert.AreEqual(new[] { "delayed a" }, Target.Log);
        }

        [UnityTest]
        public IEnumerator OnChangeDelayedAlsoWaitsOnRuntimeMembers()
        {
            yield return TypeCharacter("DelayedRuntime", 'a');

            var field = View.Q<TextField>("DelayedRuntime");

            Assert.AreEqual("a", field.text);
            Assert.AreEqual("", Target.DelayedRuntime);

            field.Blur();
            yield return Wait();

            Assert.AreEqual("a", Target.DelayedRuntime);
            Assert.AreEqual(new[] { "delayed a" }, Target.Log);
        }

        [UnityTest]
        public IEnumerator CorrectingItsOwnValueIsNotALoop()
        {
            Edit<IntegerField, int>(50, "Clamped");
            yield return Wait();

            Assert.AreEqual(10, Target.Clamped);
            Assert.AreEqual(new[] { "clamp" }, Target.Log);
            Assert.AreEqual(10, View.Q("Clamped").Q<IntegerField>().value);
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest]
        public IEnumerator ThrowingCallbackShowsAnErrorAndTheRestWorks()
        {
            LogAssert.Expect(LogType.Exception, new Regex("boom"));

            Edit<IntegerField, int>(1, "Throws");
            yield return Wait();

            Assert.IsTrue(View.Query<HelpBox>().ToList().Any(box => box.text == "boom"));

            Edit<IntegerField, int>(3, "Pair");
            yield return Wait();

            Assert.AreEqual(new[] { "pair 0>3" }, Target.Log);
        }

        // What Unity does after a real drop: it closes the undo step before the callbacks run
        private void EditInItsOwnUndoStep(int value)
        {
            EditInTheSameUndoStep(() => Target.Clamped = value);
            Undo.IncrementCurrentGroup();
        }

        private void EditInTheSameUndoStep(System.Action edit)
        {
            using (var input = NavigationSubmitEvent.GetPooled())
            {
                input.target = View.Q("Clamped");
                View.SendEvent(input);
            }

            Undo.RecordObject(Target, "Edit");
            edit();
            Undo.FlushUndoRecordObjects();
        }

        [UnityTest]
        public IEnumerator RefusedEditLeavesNoUndoStep()
        {
            LogAssert.Expect(LogType.Exception, new Regex("too big"));

            EditInItsOwnUndoStep(5);
            yield return Wait();

            EditInTheSameUndoStep(() => Target.Small = 50);
            Undo.IncrementCurrentGroup();
            yield return Wait();
            Assert.AreEqual(0, Target.Small);
            Assert.AreEqual(5, Target.Clamped);

            // Straight to the edit from before
            Undo.PerformUndo();
            yield return Wait();
            Assert.AreEqual(0, Target.Clamped);
        }

        [UnityTest]
        public IEnumerator RefusedEditKeepsTheValidOnesOfTheSameStep()
        {
            LogAssert.Expect(LogType.Exception, new Regex("too big"));

            // Like dragging a slider too far
            EditInTheSameUndoStep(() => Target.Small = 7);
            yield return Wait();
            EditInTheSameUndoStep(() => Target.Small = 50);
            yield return Wait();
            Assert.AreEqual(7, Target.Small);

            Undo.PerformUndo();
            yield return Wait();
            Assert.AreEqual(0, Target.Small);

            Undo.PerformRedo();
            yield return Wait();
            Assert.AreEqual(7, Target.Small);
        }

        [UnityTest]
        public IEnumerator UndoNeverShowsAValueThatACallbackCorrected()
        {
            EditInItsOwnUndoStep(50);
            yield return Wait();
            Assert.AreEqual(10, Target.Clamped);

            Undo.PerformUndo();
            yield return Wait();
            Assert.AreEqual(0, Target.Clamped);

            Undo.PerformRedo();
            yield return Wait();
            Assert.AreEqual(10, Target.Clamped);
        }

        [UnityTest]
        public IEnumerator EachEditKeepsItsOwnUndoStep()
        {
            EditInItsOwnUndoStep(5);
            yield return Wait();
            EditInItsOwnUndoStep(50);
            yield return Wait();
            Assert.AreEqual(10, Target.Clamped);

            Undo.PerformUndo();
            yield return Wait();
            Assert.AreEqual(5, Target.Clamped);

            Undo.PerformUndo();
            yield return Wait();
            Assert.AreEqual(0, Target.Clamped);
        }

        [UnityTest]
        public IEnumerator ErrorFloatsNextToItsFieldWithoutMovingAnything()
        {
            LogAssert.Expect(LogType.Exception, new Regex("boom"));

            var fieldBefore = View.Q("Throws").worldBound;
            var heightBefore = View.layout.height;

            Edit<IntegerField, int>(1, "Throws");
            yield return Wait();

            var popover = View.Q<MessagePopover>();
            var field = View.Q("Throws").worldBound;

            Assert.AreEqual(fieldBefore, field);
            Assert.AreEqual(heightBefore, View.layout.height);

            // Below the field, or above it when there is no room
            var distance = Mathf.Min(Mathf.Abs(popover.worldBound.yMin - field.yMax), Mathf.Abs(field.yMin - popover.worldBound.yMax));

            Assert.Less(distance, 4);
            Assert.AreEqual(field.xMin, popover.worldBound.xMin, 1);
        }

        [UnityTest]
        public IEnumerator CallbackExceptionChoosesItsLevel()
        {
            LogAssert.Expect(LogType.Warning, new Regex("'Level': message"));
            Edit<IntegerField, int>((int)MessageLevel.Warning, "Level");
            yield return Wait();
            Assert.AreEqual(HelpBoxMessageType.Warning, View.Q<MessagePopover>().messageType);

            LogAssert.Expect(LogType.Exception, new Regex("message"));
            Edit<IntegerField, int>((int)MessageLevel.Error, "Level");
            yield return Wait();
            Assert.AreEqual(HelpBoxMessageType.Error, View.Q<MessagePopover>().messageType);

            LogAssert.Expect(LogType.Log, new Regex("'Level': message"));
            Edit<IntegerField, int>((int)MessageLevel.Info, "Level");
            yield return Wait();
            Assert.AreEqual(HelpBoxMessageType.Info, View.Q<MessagePopover>().messageType);
            LogAssert.NoUnexpectedReceived();
        }

        [Test]
        public void CallbackExceptionIsAnErrorByDefault()
        {
            Assert.AreEqual(MessageLevel.Error, new CallbackException("message").Level);
        }

        [UnityTest]
        public IEnumerator ErrorIsReplacedByTheNextOneOfTheSameField()
        {
            LogAssert.Expect(LogType.Exception, new Regex("boom"));
            LogAssert.Expect(LogType.Exception, new Regex("boom"));

            Edit<IntegerField, int>(1, "Throws");
            yield return Wait();
            Edit<IntegerField, int>(2, "Throws");
            yield return Wait();

            Assert.AreEqual(1, View.Query<MessagePopover>().ToList().Count);
        }

        [UnityTest]
        public IEnumerator ErrorGoesAwayWithItsField()
        {
            LogAssert.Expect(LogType.Exception, new Regex("boom"));

            Edit<IntegerField, int>(1, "Throws");
            yield return Wait();

            View.Q("Throws").style.display = DisplayStyle.None;
            yield return Wait();

            Assert.IsNull(View.Q<MessagePopover>());
        }

        [UnityTest]
        public IEnumerator ErrorOfAHiddenFieldIsShownOnTop()
        {
            LogAssert.Expect(LogType.Exception, new Regex("boom"));

            View.Q("Throws").style.display = DisplayStyle.None;
            yield return Wait();
            Edit<IntegerField, int>(1, "Throws");
            yield return Wait();

            Assert.IsNull(View.Q<MessagePopover>());
            Assert.IsTrue(View.Query<HelpBox>().ToList().Any(box => box.text.Contains("Throws") && box.text.Contains("boom")));
        }

        [UnityTest]
        public IEnumerator UndoAndScriptChangesAreNotUserEdits()
        {
            Edit<IntegerField, int>(1, "Tracked");
            yield return Wait();
            Assert.AreEqual(new[] { "user" }, Target.Log);

            Undo.PerformUndo();
            yield return Wait();
            Assert.AreEqual("Undo 1>0", Target.Log.Last());

            Target.Tracked = 7;
            yield return Wait();
            Assert.AreEqual("External 0>7", Target.Log.Last());
            Assert.AreEqual(1, Target.Log.Count(entry => entry.StartsWith("External")));
            Assert.AreEqual(7, View.Q("Tracked").Q<IntegerField>().value);
        }

        [UnityTest]
        public IEnumerator NoticesChangesInsideLists()
        {
            Target.Numbers.Add(1);
            yield return Show(Target);

            View.Q("Numbers").Q<Foldout>().value = true;
            yield return Wait();

            View.Q("Numbers").Q<ListView>().Query<IntegerField>().ToList().First(field => field.bindingPath.Contains("data[0]")).value = 9;
            yield return Wait();

            Assert.AreEqual(9, Target.Numbers[0]);
            Assert.AreEqual(new[] { "list" }, Target.Log);
        }

        [UnityTest]
        public IEnumerator AddingAListItemIsAUserEdit()
        {
            View.Q("Numbers").Q<Foldout>().value = true;
            yield return Wait();

            Click("Numbers", "unity-list-view__add-button");
            yield return Wait();

            Assert.AreEqual(1, Target.Numbers.Count);
            Assert.AreEqual(new[] { "list" }, Target.Log);
        }

        [UnityTest]
        public IEnumerator MistakesAreShownNextToWorkingMembers()
        {
            var hostile = (Foldout)View.Q("Hostile");

            hostile.value = true;
            yield return Wait();

            var errors = hostile.Query<HelpBox>().ToList();

            foreach (var text in new[] { "Typo", "SetOnly", "WithParameter" })
            {
                Assert.IsTrue(errors.Any(box => box.text.Contains(text)), text);
            }

            Assert.IsNotNull(hostile.Q("Dictionary"));
            Assert.IsNotNull(hostile.Q("Self"));
            Assert.IsNull(hostile.Q("Ignored"));
            Assert.IsFalse(hostile.Q("WithParameter").enabledSelf);

            hostile.value = false;
        }

        [UnityTest]
        public IEnumerator ButtonsTriggerCallbacks()
        {
            Click("SetA");
            yield return Wait();

            Assert.AreEqual((100, 101, 102), (Target.A, Target.B, Target.C));

            Undo.PerformUndo();
            yield return Wait();

            Assert.AreEqual((0, 0, 0), (Target.A, Target.B, Target.C));
        }

        [UnityTest]
        public IEnumerator RuntimeMembersWork()
        {
            Edit<IntegerField, int>(4, "Runtime");
            yield return Wait();

            Assert.AreEqual(4, Target.Runtime);
            Assert.AreEqual(new[] { "runtime 4" }, Target.Log);

            Target.Locked = 6;
            Target.Runtime = 8;
            yield return Wait();

            Assert.AreEqual(12, ((IntegerField)View.Q("Computed")).value);
            Assert.AreEqual(8, ((IntegerField)View.Q("Runtime")).value);
        }

        [UnityTest]
        public IEnumerator RuntimePropertiesInsideASerializedStructWork()
        {
            Edit<IntegerField, int>(8, "Struct", "Double");
            yield return Wait();

            Assert.AreEqual(4, Target.Struct.Source);
            Assert.AreEqual(1, Target.Struct.Counter);
            Assert.AreEqual(4, View.Q("Struct").Q("Source").Q<IntegerField>().value);
            Assert.AreEqual(12, ((IntegerField)View.Q("Struct").Q("Triple")).value);

            Undo.PerformUndo();
            yield return Wait();

            Assert.AreEqual(0, Target.Struct.Source);
            Assert.AreEqual(0, Target.Struct.Counter);
            Assert.AreEqual(0, ((IntegerField)View.Q("Struct").Q("Double")).value);
        }

        [UnityTest]
        public IEnumerator PropertiesInsideARuntimeObjectWork()
        {
            var foldout = (Foldout)View.Q("NodeProperty");

            foldout.value = true;
            Target.NodeProperty = new RuntimeNode();
            yield return Wait();

            Edit<TextField, string>("abc", "NodeProperty", "Title");
            yield return Wait();

            Assert.AreEqual("abc", Target.NodeProperty.Title);
            Assert.AreEqual(3, ((IntegerField)foldout.Q("TitleLength")).value);

            Target.NodeProperty = null;
            yield return Wait();

            Assert.IsNull(foldout.Q("Title"));

            foldout.value = false;
        }

        [UnityTest]
        public IEnumerator NullObjectsAreOnlyCreatedOnRequest()
        {
            var node = (Foldout)View.Q("Node");

            node.value = true;
            yield return Wait();
            Assert.IsNull(Target.Node);

            using (var submit = NavigationSubmitEvent.GetPooled())
            {
                var create = node.Q<Button>();
                submit.target = create;
                create.SendEvent(submit);
            }
            yield return Wait();

            Assert.IsNotNull(Target.Node);
            Assert.IsNull(Target.Node.Next);
            Assert.IsNotNull(node.Q("Value"));

            node.value = false;
        }

        [UnityTest]
        public IEnumerator HiddenAndReadOnlyWork()
        {
            Assert.IsNull(View.Q("C"));
            Assert.IsFalse(View.Q("Locked").enabledSelf);
            Assert.IsFalse(View.Q("Computed").enabledSelf);
            Assert.IsTrue(View.Q("A").enabledSelf);
            yield break;
        }

        [UnityTest]
        public IEnumerator MultipleTargetsAllGetCallbacks()
        {
            var second = Object.AddComponent<TestComponent>();
            yield return Show(Target, second);

            Edit<IntegerField, int>(5, "Nested", "Source");
            Click("SetA");
            yield return Wait();

            foreach (var target in new[] { Target, second })
            {
                Assert.AreEqual((5, 1, 100, 102), (target.Nested.Source, target.Nested.Counter, target.A, target.C));
            }
        }

        [UnityTest]
        public IEnumerator ReportsHierarchyChangesOfItselfAndParents([Values(0, 1, 2)] int inspectors)
        {
            if (inspectors == 0)
            {
                View.RemoveFromHierarchy();
            }

            if (inspectors == 2)
            {
                Host.rootVisualElement.Add(new ToolkitView(new SerializedObject(Target)));
            }

            var parent = new GameObject("Parent").transform;
            var grandparent = new GameObject("Grandparent").transform;

            IEnumerator Expect(string expected)
            {
                yield return Wait();
                Assert.AreEqual(new[] { expected }, Target.Log.ToArray());
                Target.Log.Clear();
            }

            yield return Wait();
            Target.Log.Clear();

            Target.transform.SetParent(parent);
            yield return Expect("Parent Self");

            parent.SetParent(grandparent);
            yield return Expect("Parent Parent");

            grandparent.name = "Renamed";
            EditorUtility.SetDirty(grandparent.gameObject);
            yield return Expect("Name Renamed");

            parent.gameObject.AddComponent<BoxCollider>();
            yield return Expect("Components Parent");

            grandparent.gameObject.SetActive(false);
            yield return Expect("Active Renamed");

            new GameObject("Child").transform.SetParent(Target.transform);
            yield return Expect("Children Self");

            var unrelated = new GameObject("Unrelated");
            yield return Wait();
            Assert.IsEmpty(Target.Log);
            UnityEngine.Object.DestroyImmediate(unrelated);
        }

        [UnityTest]
        public IEnumerator HierarchyCallbacksCascadeButAreNotReportedAsExternal([Values] bool isInspected)
        {
            if (!isInspected)
            {
                View.RemoveFromHierarchy();
            }

            yield return Wait();
            Target.Log.Clear();
            Target.EditOnHierarchyChange = true;

            new GameObject("Child").transform.SetParent(Target.transform);
            yield return Wait();

            Assert.AreEqual(new[] { "Children Self", "c 1 Callback", "user" }, Target.Log);

            if (isInspected)
            {
                Assert.AreEqual(1, View.Q("Tracked").Q<IntegerField>().value);
            }
        }

        [UnityTest]
        public IEnumerator HierarchyCallbacksThatTriggerEachOtherStop()
        {
            View.RemoveFromHierarchy();

            var first = new GameObject("A").AddComponent<HierarchyPingPong>();
            var second = new GameObject("B").AddComponent<HierarchyPingPong>();
            yield return Wait();

            first.Other = second;
            second.name = "B2";
            yield return Wait();
            Assert.AreEqual((0, 1), (first.Count, second.Count));

            second.Other = first;
            LogAssert.Expect(LogType.Warning, new Regex("keep triggering each other"));
            first.name = "A2";
            yield return Wait();

            var count = first.Count;
            yield return Wait();
            Assert.AreEqual(count, first.Count);

            UnityEngine.Object.DestroyImmediate(first.gameObject);
            UnityEngine.Object.DestroyImmediate(second.gameObject);
        }

        [UnityTest]
        public IEnumerator TwoInspectorsReportOnce()
        {
            Host.rootVisualElement.Add(new ToolkitView(new SerializedObject(Target)));
            yield return Wait();

            Edit<IntegerField, int>(1, "Tracked");
            yield return Wait();
            Assert.AreEqual(new[] { "user" }, Target.Log);

            Target.Tracked = 5;
            yield return Wait();
            Assert.AreEqual(new[] { "user", "External 1>5" }, Target.Log);
        }

        [UnityTest]
        public IEnumerator InspectorsUseIt()
        {
            var editor = Editor.CreateEditor(Target);

            Assert.IsInstanceOf<ToolkitView>(editor.CreateInspectorGUI());
            UnityEngine.Object.DestroyImmediate(editor);
            yield break;
        }
    }
}
