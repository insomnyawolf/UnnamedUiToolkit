using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace UnnamedUiToolkit.Tests
{
    public class GroupTests
    {
        private GameObject Object;
        private ToolkitView View;

        [SetUp]
        public void SetUp()
        {
            Object = new GameObject();
            View = new ToolkitView(new SerializedObject(Object.AddComponent<GroupedComponent>()));
        }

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
