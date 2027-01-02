using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace UnnamedUiToolkit.Tests
{
    public class GroupTests
    {
        private class Window : EditorWindow { }

        private const string AdvancedKey = "UnnamedUiToolkit/Group/UnnamedUiToolkit.Tests.GroupedComponent/Rare";

        private GameObject Object;
        private ToolkitView View;

        [SetUp]
        public void SetUp()
        {
            SessionState.EraseBool(AdvancedKey);
            Object = new GameObject();
            View = CreateView(Object.AddComponent<GroupedComponent>());
        }

        private static ToolkitView CreateView(GroupedComponent target) => new(new SerializedObject(target));

        private static Foldout AdvancedOf(ToolkitView view) => view.Q("Rare").GetFirstAncestorOfType<Foldout>();

        [TearDown]
        public void TearDown() => UnityEngine.Object.DestroyImmediate(Object);

        private static string TitleOf(VisualElement group) => group.Q<Label>().text;

        private string GroupOf(string member)
        {
            var group = View.Q(member).GetFirstAncestorOfType<GroupView>();

            return group is null ? null : TitleOf(group);
        }

        [Test]
        public void MembersStayInTheGroupUntilTheNextOne()
        {
            Assert.IsNull(GroupOf("Outside"));
            Assert.AreEqual("First", GroupOf("A"));
            Assert.AreEqual("First", GroupOf("B"));
            Assert.AreEqual("First", GroupOf("Press"));
            Assert.AreEqual("Warning", GroupOf("C"));
            Assert.AreEqual("Warning", GroupOf("Values"));
            Assert.AreEqual("Broken", GroupOf("D"));
        }

        [Test]
        public void NestedClassesHaveTheirOwnGroups()
        {
            Assert.AreEqual("Nested group", GroupOf("Inside"));
        }

        [Test]
        public void OnlyTooltipsHaveTheHelpIcon()
        {
            var first = View.Q("A").GetFirstAncestorOfType<GroupView>();
            var warning = View.Q("C").GetFirstAncestorOfType<GroupView>();

            Assert.IsNull(first[0].Q<Image>());
            Assert.IsNotNull(warning[0].Q<Image>());
            Assert.AreEqual("careful", warning[0].tooltip);
            Assert.AreEqual(Color.red, warning.style.borderLeftColor.value);
        }

        [Test]
        public void FoldableGroupsStartClosed()
        {
            Assert.AreEqual("Advanced", GroupOf("Rare"));
            Assert.AreEqual("Advanced", GroupOf("Rarer"));
            Assert.IsNull(View.Q("A").GetFirstAncestorOfType<Foldout>());
            Assert.IsFalse(AdvancedOf(View).value);
            Assert.AreEqual("rarely needed", AdvancedOf(View).Q<Toggle>().tooltip);
            Assert.IsNotNull(AdvancedOf(View).Q<Toggle>().Q<Image>());
        }

        [UnityTest]
        public IEnumerator FoldableGroupsLineUpAndRememberTheirState()
        {
            var host = ScriptableObject.CreateInstance<Window>();

            host.position = new Rect(50, 50, 500, 800);
            host.Show();
            host.rootVisualElement.Add(View);

            var advanced = AdvancedOf(View);

            advanced.value = true;

            yield return null;
            yield return null;

            var titleStart = advanced.Q<Toggle>().Q<Label>().worldBound.xMin;
            var normalTitleStart = View.Q("A").GetFirstAncestorOfType<GroupView>().Q<Label>().worldBound.xMin;

            Assert.AreEqual(normalTitleStart, titleStart, 3);
            Assert.AreEqual(View.Q("A").worldBound.xMin, View.Q("Rare").worldBound.xMin, 1);
            Assert.GreaterOrEqual(advanced.worldBound.xMin, advanced.GetFirstAncestorOfType<GroupView>().worldBound.xMin);

            // A toggle inside is not the one of the group
            View.Q("Rare").Q<Toggle>().value = true;

            yield return null;

            Assert.IsTrue(SessionState.GetBool(AdvancedKey, false));
            Assert.IsTrue(AdvancedOf(CreateView(Object.GetComponent<GroupedComponent>())).value);

            View.Q("Rare").Q<Toggle>().value = false;

            yield return null;

            Assert.IsTrue(SessionState.GetBool(AdvancedKey, false));

            advanced.value = false;

            yield return null;

            Assert.IsFalse(SessionState.GetBool(AdvancedKey, true));

            host.Close();
        }

        [UnityTest]
        public IEnumerator GroupsWithoutVisibleMembersAreHidden()
        {
            var target = Object.AddComponent<HiddenGroupComponent>();
            var view = new ToolkitView(new SerializedObject(target));
            var host = ScriptableObject.CreateInstance<Window>();

            host.Show();
            host.rootVisualElement.Add(view);

            yield return null;
            yield return null;

            CollectionAssert.IsEmpty(VisibleGroups());

            target.Flag = true;

            yield return Wait();

            CollectionAssert.AreEqual(new[] { "Normal", "Foldable" }, VisibleGroups());

            target.Flag = false;

            yield return Wait();

            CollectionAssert.IsEmpty(VisibleGroups());
            host.Close();

            string[] VisibleGroups() => view.Query<GroupView>().ToList()
                .Where(group => group.resolvedStyle.display != DisplayStyle.None)
                .Select(TitleOf)
                .ToArray();
        }

        private static IEnumerator Wait()
        {
            var end = EditorApplication.timeSinceStartup + 0.35;

            while (EditorApplication.timeSinceStartup < end)
            {
                yield return null;
            }
        }

        [Test]
        public void WrongColorsAreReported()
        {
            Assert.IsTrue(View.Query<HelpBox>().ToList().Any(box => box.text.Contains("'nope' isn't a color")));
        }

        [Test]
        public void DescriptionsAreBelowTheirMember()
        {
            var member = View.Q("B");
            var next = (Label)member.parent[member.parent.IndexOf(member) + 1];

            Assert.AreEqual("about b", next.text);
        }
    }
}
