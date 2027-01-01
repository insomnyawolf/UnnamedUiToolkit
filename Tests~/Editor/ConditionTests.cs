using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace UnnamedUiToolkit.Tests
{
    public class ConditionTests
    {
        private class Window : EditorWindow { }

        private GameObject Object;
        private ConditionComponent Target;
        private Window Host;
        private ToolkitView View;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            Object = new GameObject();
            Target = Object.AddComponent<ConditionComponent>();
            Host = ScriptableObject.CreateInstance<Window>();
            Host.Show();

            yield return Show(Target);
        }

        [TearDown]
        public void TearDown()
        {
            Host.Close();
            UnityEngine.Object.DestroyImmediate(Object);
        }

        private IEnumerator Show(params UnityEngine.Object[] targets)
        {
            View?.RemoveFromHierarchy();
            View = new ToolkitView(new SerializedObject(targets));
            Host.rootVisualElement.Add(View);

            yield return Wait();
        }

        private static IEnumerator Wait()
        {
            var end = EditorApplication.timeSinceStartup + 0.35;

            while (EditorApplication.timeSinceStartup < end)
            {
                yield return null;
            }
        }

        private bool IsVisible(params string[] path)
        {
            VisualElement current = View;

            foreach (var name in path)
            {
                current = current.Q(name);
            }

            return IsVisible(current);
        }

        private static bool IsVisible(VisualElement element)
        {
            for (var current = element; current != null; current = current.parent)
            {
                if (current.resolvedStyle.display == DisplayStyle.None) return false;
            }

            return true;
        }

        [UnityTest]
        public IEnumerator EditingTheOtherMemberShowsAndHides()
        {
            var title = View.Query<Label>().ToList().Single(label => label.text == "conditional title");

            foreach (var isOn in new[] { false, true, false })
            {
                View.Q("Flag").Q<Toggle>().value = isOn;
                yield return Wait();

                Assert.AreEqual(isOn, IsVisible("WhenOn"));
                Assert.AreEqual(isOn, IsVisible(title));
                Assert.AreEqual(!isOn, IsVisible("WhenOff"));
                Assert.AreEqual(isOn, IsVisible("WholeObject"));
                Assert.AreEqual(isOn, IsVisible("WholeObject", "InnerFlag"));
                Assert.AreEqual(isOn, IsVisible("Runtime"));
            }
        }

        [UnityTest]
        public IEnumerator ComparesWithValuesAndMethods()
        {
            Assert.IsFalse(IsVisible("WhenHead"));
            Assert.IsFalse(IsVisible("WhenFive"));
            Assert.IsFalse(IsVisible("Go"));

            Target.Bone = HumanBodyBones.Head;
            Target.Number = 5;
            yield return Wait();

            Assert.IsTrue(IsVisible("WhenHead"));
            Assert.IsTrue(IsVisible("WhenFive"));
            Assert.IsFalse(IsVisible("Go"));

            Target.Number = 11;
            yield return Wait();

            Assert.IsFalse(IsVisible("WhenFive"));
            Assert.IsTrue(IsVisible("Go"));
        }

        [UnityTest]
        public IEnumerator NestedConditionsUseTheirOwnClass()
        {
            Target.Flag = true;
            Target.Inner.InnerFlag = true;
            yield return Wait();

            Assert.IsTrue(IsVisible("Inner", "InnerValue"));
            Assert.IsFalse(IsVisible("WholeObject", "InnerValue"));
        }

        [UnityTest]
        public IEnumerator EnableIfOnlyDisables()
        {
            Assert.IsTrue(IsVisible("Editable"));
            Assert.IsFalse(View.Q("Editable").enabledSelf);

            Target.Flag = true;
            yield return Wait();

            Assert.IsTrue(View.Q("Editable").enabledSelf);
            Assert.IsFalse(View.Q("AlwaysLocked").enabledSelf);

            Assert.IsTrue(IsVisible("Both"));
            Assert.IsFalse(View.Q("Both").enabledSelf);

            Target.Number = 11;
            yield return Wait();

            Assert.IsTrue(View.Q("Both").enabledSelf);
        }

        [UnityTest]
        public IEnumerator HideIsTheSameAsShowIfFalse()
        {
            Assert.IsNull(View.Q("Hidden"));
            Assert.IsNull(View.Q("NeverShown"));
            Assert.IsTrue(IsVisible("AlwaysShown"));
            yield break;
        }

        [UnityTest]
        public IEnumerator OneSelectedObjectIsEnough()
        {
            var second = Object.AddComponent<ConditionComponent>();

            second.Flag = true;
            yield return Show(Target, second);

            Assert.IsTrue(IsVisible("WhenOn"));
            Assert.IsTrue(IsVisible("WhenOff"));
        }

        [UnityTest]
        public IEnumerator MistakesShowAnErrorAndTheMember()
        {
            var errors = View.Query<HelpBox>().ToList().Select(box => box.text).ToList();

            Assert.AreEqual(2, errors.Count);
            Assert.IsTrue(errors.Any(text => text.Contains("WithTypo") && text.Contains("'Typo'")));
            Assert.IsTrue(errors.Any(text => text.Contains("NotABool") && text.Contains("Single")));
            Assert.IsTrue(IsVisible("WithTypo"));
            Assert.IsTrue(IsVisible("NotABool"));
            yield break;
        }
    }
}
