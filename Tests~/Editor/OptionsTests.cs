using System.Collections;
using System.Linq;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace UnnamedUiToolkit.Tests
{
    public class OptionsTests
    {
        private class Window : EditorWindow { }

        private OptionsComponent Target;
        private OptionsComponent Other;
        private Window Host;
        private ToolkitView View;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            Target = new GameObject("Target").AddComponent<OptionsComponent>();
            Other = new GameObject("Other").AddComponent<OptionsComponent>();
            Host = ScriptableObject.CreateInstance<Window>();
            Host.position = new Rect(50, 50, 500, 700);
            Host.Show();

            yield return Show(Target);
        }

        [TearDown]
        public void TearDown()
        {
            Host.Close();
            Object.DestroyImmediate(Target.gameObject);
            Object.DestroyImmediate(Other.gameObject);
        }

        private IEnumerator Show(params Object[] targets)
        {
            View?.RemoveFromHierarchy();
            View = new ToolkitView(new SerializedObject(targets));
            Host.rootVisualElement.Add(View);

            yield return Wait();

            Undo.IncrementCurrentGroup();
        }

        private static IEnumerator Wait(double seconds = 0.5)
        {
            var end = EditorApplication.timeSinceStartup + seconds;

            while (EditorApplication.timeSinceStartup < end)
            {
                yield return null;
            }
        }

        private OptionsField<T> FieldOf<T>(string member) => View.Q(member).Q<OptionsField<T>>();

        private string TextOf(string member) => View.Q(member).Q<TextElement>(className: PopupField<string>.textUssClassName).text;

        private bool HasBox(string text) => View.Query<HelpBox>().ToList().Any(box => box.text.Contains(text));

        [UnityTest]
        public IEnumerator ChoosingSavesTheValue()
        {
            Assert.AreEqual("one", TextOf("Name"));
            Assert.AreEqual("10", TextOf("Number"));
            Assert.AreEqual("tip", View.Q("Name").tooltip);

            FieldOf<string>("Name").Choose("two");
            FieldOf<int>("Number").Choose(20);

            yield return Wait();

            Assert.AreEqual("two", Target.Name);
            Assert.AreEqual(20, Target.Number);
            Assert.AreEqual("two", TextOf("Name"));
            Assert.AreEqual(1, Target.ChangeCount);

            Undo.PerformUndo();

            yield return Wait();

            Assert.AreEqual("one", Target.Name);
            Assert.AreEqual("one", TextOf("Name"));
        }

        [UnityTest]
        public IEnumerator WorksOnRuntimeMembers()
        {
            FieldOf<string>("Runtime").Choose("three");

            yield return Wait();

            Assert.AreEqual("three", Target.Runtime);
            Assert.AreEqual(1, Target.ChangeCount);

            Target.Runtime = "two";

            yield return Wait();

            Assert.AreEqual("two", TextOf("Runtime"));
        }

        [UnityTest]
        public IEnumerator WorksOnUnityObjects()
        {
            Assert.AreEqual("None", TextOf("Place"));

            Target.Places = new[] { Target.transform, Other.transform };

            yield return Wait();

            FieldOf<Object>("Place").Choose(Other.transform);
            FieldOf<Object>("AnyComponent").Choose(Target.transform);

            yield return Wait();

            Assert.AreSame(Other.transform, Target.Place);
            Assert.AreSame(Target.transform, Target.AnyComponent);
            Assert.AreEqual("Other", TextOf("Place"));
        }

        [UnityTest]
        public IEnumerator MissingValuesAreKept()
        {
            Target.Names.Remove("one");

            yield return Wait();

            Assert.AreEqual("one (missing)", TextOf("Name"));
            Assert.AreEqual("one (missing)", TextOf("Runtime"));
            Assert.AreEqual("one", Target.Name);
        }

        [UnityTest]
        public IEnumerator SeveralObjectsCanDiffer()
        {
            Other.Name = "two";
            Other.Runtime = "two";

            yield return Show(Target, Other);

            Assert.AreEqual("\u2014", TextOf("Name"));
            Assert.AreEqual("two", Other.Name, "Opening the inspector can't change anything");

            Assert.AreEqual("\u2014", TextOf("Runtime"));

            FieldOf<string>("Runtime").Choose("one");

            Assert.AreEqual("one", Other.Runtime);

            yield return Wait();

            Undo.IncrementCurrentGroup();
            Other.ChangeCount = 0;

            // The one that the first object already has
            FieldOf<string>("Name").Choose("one");

            yield return Wait();

            Assert.AreEqual("one", Target.Name);
            Assert.AreEqual("one", Other.Name);
            Assert.AreEqual("one", TextOf("Name"));
            Assert.AreEqual(1, Other.ChangeCount);

            Undo.PerformUndo();

            yield return Wait();

            Assert.AreEqual("two", Other.Name);
            Assert.AreEqual("\u2014", TextOf("Name"));
        }

        [UnityTest]
        public IEnumerator OnlySharedValuesAreOffered()
        {
            var source = TypeModel.For(typeof(OptionsComponent)).Members.Single(member => member.Name == "Name").Options;

            Other.Names.Remove("two");

            CollectionAssert.AreEqual(new[] { "one", "three" }, source.Read<string>(new object[] { Target, Other }));
            yield break;
        }

        // It closes when its window loses the focus, so nothing here can wait for the next frame
        [UnityTest]
        public IEnumerator TheSearchOpensAndChooses()
        {
            var button = View.Q("Number").Q<Button>();

            using (var submit = NavigationSubmitEvent.GetPooled())
            {
                submit.target = button;
                button.SendEvent(submit);
            }

            var search = FindSearch();

            Assert.IsNotNull(search);
            search.Choose(1);

            yield return Wait();

            Assert.AreEqual(20, Target.Number);
            Assert.IsNull(FindSearch(), "It closes after choosing");
        }

        private static SearchView FindSearch()
        {
            return Resources.FindObjectsOfTypeAll<EditorWindow>()
                .Select(window => window.rootVisualElement.Q<SearchView>())
                .SingleOrDefault(search => search != null);
        }

        [UnityTest]
        public IEnumerator MistakesAreShown()
        {
            Assert.IsTrue(HasBox("called 'Typo'"));
            Assert.IsTrue(HasBox("'Names' has to be a list or an array of Int32"));
            Assert.IsTrue(HasBox("only works on string, int, float and Unity objects"));

            LogAssert.Expect(LogType.Exception, new Regex("no options today"));
            Target.IsBroken = true;

            yield return Wait();

            Assert.IsTrue(HasBox("The options failed: no options today"));

            Target.IsBroken = false;

            yield return Wait();

            Assert.IsFalse(HasBox("no options today"));
        }
    }
}
