using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace UnnamedUiToolkit.Tests
{
    public class InlineTests
    {
        private class Window : EditorWindow { }

        private GameObject Object;
        private InlineComponent Target;
        private Window Host;
        private ToolkitView View;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            Object = new GameObject();
            Target = Object.AddComponent<InlineComponent>();
            Host = ScriptableObject.CreateInstance<Window>();
            Host.Show();

            View = new ToolkitView(new SerializedObject(Target));
            Host.rootVisualElement.Add(View);

            yield return Wait();

            Undo.IncrementCurrentGroup();
        }

        [TearDown]
        public void TearDown()
        {
            Host.Close();
            UnityEngine.Object.DestroyImmediate(Object);
        }

        private static IEnumerator Wait()
        {
            var end = EditorApplication.timeSinceStartup + 0.35;

            while (EditorApplication.timeSinceStartup < end)
            {
                yield return null;
            }
        }

        private static bool IsVisible(VisualElement element)
        {
            for (var current = element; current != null; current = current.parent)
            {
                if (current.resolvedStyle.display == DisplayStyle.None) return false;
            }

            return true;
        }

        private bool IsTextVisible(string text)
        {
            var elements = View.Query<TextElement>().ToList();

            return elements.Any(element => element.text == text && IsVisible(element));
        }

        private static void Click(VisualElement button)
        {
            using var submit = NavigationSubmitEvent.GetPooled();

            submit.target = button;
            button.SendEvent(submit);
        }

        [UnityTest]
        public IEnumerator OnlyTheMembersAreVisible()
        {
            Assert.IsTrue(IsVisible(View.Q("Plain").Q("PlainValue")));
            Assert.IsTrue(IsVisible(View.Q("Struct").Q("Source")));
            Assert.IsFalse(IsTextVisible("Plain"));
            Assert.IsFalse(IsTextVisible("Struct"));

            var outerField = View.Q("Flag");
            var innerField = View.Q("Plain").Q("PlainValue");

            Assert.AreEqual(outerField.worldBound.x, innerField.worldBound.x, "It should not be indented");
            yield break;
        }

        [UnityTest]
        public IEnumerator EventsAndUndoWork()
        {
            View.Q("Struct").Q("Source").Q<IntegerField>().value = 5;
            yield return Wait();

            Assert.AreEqual(5, Target.Struct.Source);
            Assert.AreEqual(1, Target.Struct.Counter);

            Undo.PerformUndo();
            yield return Wait();

            Assert.AreEqual(0, Target.Struct.Source);
            Assert.AreEqual(0, Target.Struct.Counter);
        }

        [UnityTest]
        public IEnumerator NullObjectsKeepTheirNameAndCanBeCreated()
        {
            var runtime = View.Q("Runtime");

            Assert.IsTrue(IsTextVisible("Runtime: None"));
            Assert.IsNull(runtime.Q("Title"));

            Click(runtime.Q<Button>());
            yield return Wait();

            Assert.IsNotNull(Target.Runtime);
            Assert.IsFalse(IsTextVisible("Runtime: None"));
            Assert.IsTrue(IsVisible(runtime.Q("Title")));
        }

        [UnityTest]
        public IEnumerator ConditionsHideAllTheMembers()
        {
            var member = View.Q("Conditional").Q("PlainValue");

            Assert.IsFalse(IsVisible(member));

            Target.Flag = true;
            yield return Wait();

            Assert.IsTrue(IsVisible(member));
        }

        [UnityTest]
        public IEnumerator MistakesShowAnErrorAndTheMember()
        {
            var errors = View.Query<HelpBox>().ToList().Select(box => box.text).ToList();

            Assert.AreEqual(2, errors.Count);
            Assert.IsTrue(errors.Any(text => text.Contains("NotNested")));
            Assert.IsTrue(errors.Any(text => text.Contains("Loop.Again")));
            Assert.IsTrue(IsVisible(View.Q("NotNested")));

            // The part that repeats itself keeps its foldout
            Assert.IsTrue(IsVisible(View.Q("Loop").Q("LoopValue")));
            Assert.IsTrue(IsTextVisible("Again"));
            yield break;
        }
    }
}
