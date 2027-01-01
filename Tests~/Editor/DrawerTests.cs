using System;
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
    public class BadgeDrawer : AttributeDrawer<BadgeAttribute>
    {
        public override VisualElement Before(BadgeAttribute badge, DrawContext context)
        {
            if (badge.Throws) throw new InvalidOperationException("bad badge");

            return new Label($"before {badge.Text} {context.Path}");
        }

        public override VisualElement After(BadgeAttribute badge, DrawContext context) =>
            context.Member is null ? new Label("after class") : new Label($"after {badge.Text} {context.Value}");

        public override void Modify(BadgeAttribute badge, VisualElement container, DrawContext context) => container.tooltip = badge.Text;
    }

    public class DrawerTests
    {
        private class Window : EditorWindow { }

        private GameObject Object;
        private Window Host;
        private ToolkitView View;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            LogAssert.Expect(LogType.Exception, new Regex("bad badge"));

            Object = new GameObject();
            Host = ScriptableObject.CreateInstance<Window>();
            Host.Show();
            View = new ToolkitView(new SerializedObject(Object.AddComponent<DecoratedComponent>()));
            Host.rootVisualElement.Add(View);

            var end = EditorApplication.timeSinceStartup + 0.35;

            while (EditorApplication.timeSinceStartup < end)
            {
                yield return null;
            }
        }

        [TearDown]
        public void TearDown()
        {
            Host.Close();
            UnityEngine.Object.DestroyImmediate(Object);
        }

        private int IndexOf(Func<VisualElement, bool> predicate) => View.Query().ToList().FindIndex(element => predicate(element));

        [UnityTest]
        public IEnumerator HeadersWorkEverywhereAndOnlyOnce()
        {
            foreach (var (text, member) in new[] { ("field", "Field"), ("auto", "Auto"), ("computed", "Computed"), ("runtime", "Runtime"), ("nested", "Nested"), ("button", "Go") })
            {
                var labels = View.Query<Label>(className: "unity-header-drawer__label").ToList().Where(label => label.text == text).ToList();

                Assert.AreEqual(1, labels.Count, text);

                // PropertyField has its header inside
                if (View.Q(member) is PropertyField field && field.Contains(labels[0])) continue;

                Assert.Less(IndexOf(element => element == labels[0]), IndexOf(element => element.name == member), text);
            }

            Assert.AreEqual(33, View.Q("Spaced").parent[0].style.height.value.value);
            yield break;
        }

        /// <summary>The text Unity would show with the mouse over the element.</summary>
        private static string Hover(VisualElement element)
        {
            using var tooltipEvent = TooltipEvent.GetPooled();

            tooltipEvent.target = element;
            element.SendEvent(tooltipEvent);

            return tooltipEvent.tooltip;
        }

        [UnityTest]
        public IEnumerator TooltipsWorkEverywhere()
        {
            Assert.AreEqual("tip field", Hover(View.Q("Field").Q<IntegerField>().labelElement));
            Assert.AreEqual("tip auto", Hover(View.Q("Auto").Q<IntegerField>().labelElement));
            Assert.AreEqual("tip button", Hover(View.Q("Go")));

            // Read only, so it is disabled
            Assert.AreEqual("tip computed", Hover(((IntegerField)View.Q("Computed")).labelElement));

            Assert.AreEqual("tip nested", Hover(View.Q("Nested").Q<Toggle>()));
            yield break;
        }

        [UnityTest]
        public IEnumerator TooltipsStayOnTheirMember()
        {
            // They only have the one that BadgeDrawer puts on the whole inspector
            var nestedMember = View.Q("Nested").Q("Plain").Q<IntegerField>().labelElement;
            var memberWithoutTooltip = View.Q("Inner").Q<Toggle>();

            Assert.AreEqual("class", Hover(nestedMember));
            Assert.AreEqual("class", Hover(memberWithoutTooltip));
            yield break;
        }

        [UnityTest]
        public IEnumerator CustomDrawersWorkOnMembersAndClasses()
        {
            var group = View.Q("Custom").parent;

            Assert.AreEqual("before custom Custom", ((Label)group[0]).text);
            Assert.AreEqual("after custom 7", ((Label)group[2]).text);
            Assert.AreEqual("custom", group.tooltip);

            var first = IndexOf(element => element is Label { text: "before class " });
            var last = IndexOf(element => element is Label { text: "after class" });

            Assert.That(first, Is.GreaterThan(0).And.LessThan(IndexOf(element => element.name == "Field")));
            Assert.Greater(last, IndexOf(element => element.name == "Inner"));
            yield break;
        }

        [UnityTest]
        public IEnumerator CustomDrawersWorkInsideNestedClasses()
        {
            Assert.IsTrue(View.Q("Inner").Query<Label>().ToList().Any(label => label.text == "before inner Inner.Value"));
            yield break;
        }

        [UnityTest]
        public IEnumerator BrokenDrawersDontHideTheMember()
        {
            Assert.IsNotNull(View.Q("Broken").Q<IntegerField>());
            Assert.IsTrue(View.Query<HelpBox>().ToList().Any(box => box.text.Contains("bad badge")));
            yield break;
        }
    }
}
