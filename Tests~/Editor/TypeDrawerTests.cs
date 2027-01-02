using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace UnnamedUiToolkit.Tests
{
    public class TypeDrawnComponentDrawer : TypeDrawer<TypeDrawnComponent>
    {
        public override VisualElement Before(TypeDrawnComponent target, DrawContext context) => new Label($"before {target.name}");
        public override VisualElement After(TypeDrawnComponent target, DrawContext context) => new Label($"after {target.name}");
    }

    public class TypeDrawnInnerDrawer : TypeDrawer<TypeDrawnInner>
    {
        public override VisualElement After(TypeDrawnInner target, DrawContext context) => new Label($"inner {target.InnerValue} {context.Path}");
    }

    public class TypeDrawerTests
    {
        private GameObject Object;

        [SetUp]
        public void SetUp() => Object = new GameObject("Target");

        [TearDown]
        public void TearDown() => UnityEngine.Object.DestroyImmediate(Object);

        private ToolkitView CreateView<T>() where T : Component => new(new SerializedObject(Object.AddComponent<T>()));

        private static int IndexOf(ToolkitView view, string text)
        {
            var label = view.Query<Label>().ToList().Single(label => label.text == text);

            return view.Query().ToList().IndexOf(label);
        }

        [Test]
        public void AddsAroundTheMembers()
        {
            var view = CreateView<TypeDrawnComponent>();
            var firstMember = view.Query().ToList().IndexOf(view.Q("Value"));

            Assert.Less(IndexOf(view, "class title"), IndexOf(view, "before Target"));
            Assert.Less(IndexOf(view, "before Target"), firstMember);
            Assert.Less(firstMember, IndexOf(view, "inner 3 Inner"));
            Assert.Less(IndexOf(view, "inner 3 Inner"), IndexOf(view, "after Target"));
        }

        [Test]
        public void WorksOnTheClassesThatInherit()
        {
            var view = CreateView<TypeDrawnChild>();

            Assert.Less(view.Query().ToList().IndexOf(view.Q("ChildValue")), IndexOf(view, "after Target"));
        }
    }
}
