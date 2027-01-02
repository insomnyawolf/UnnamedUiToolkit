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
    public class MessageTests
    {
        private class Window : EditorWindow { }

        private MessageComponent Target;
        private MessageComponent Other;
        private Window Host;
        private ToolkitView View;

        [SetUp]
        public void SetUp()
        {
            Target = new GameObject("Target").AddComponent<MessageComponent>();
            Other = new GameObject("Other").AddComponent<MessageComponent>();
            Host = ScriptableObject.CreateInstance<Window>();
            Host.Show();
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
        }

        private static IEnumerator Wait(double seconds = 0.5)
        {
            var end = EditorApplication.timeSinceStartup + seconds;

            while (EditorApplication.timeSinceStartup < end)
            {
                yield return null;
            }
        }

        private HelpBox[] Find(string text) => View.Query<HelpBox>().Where(box => box.text.Contains(text)).ToList().ToArray();

        private int IndexOf(VisualElement wanted) => View.Query().ToList().IndexOf(wanted);

        [UnityTest]
        public IEnumerator FixedMessagesAreAboveTheirMember()
        {
            yield return Show(Target);

            var onClass = Find("about the class").Single();
            var onMember = Find("about speed").Single();

            Assert.AreEqual(HelpBoxMessageType.Warning, onClass.messageType);
            Assert.AreEqual(HelpBoxMessageType.Info, onMember.messageType);
            Assert.Less(IndexOf(onClass), IndexOf(onMember));
            Assert.Less(IndexOf(onMember), IndexOf(View.Q("Speed")));
        }

        [UnityTest]
        public IEnumerator LiveMessagesFollowTheValue()
        {
            yield return Show(Target);

            Assert.IsEmpty(Find("too fast"));

            Target.Speed = 200;

            yield return Wait();

            Assert.AreEqual(HelpBoxMessageType.Error, Find("200 is too fast").Single().messageType);

            Target.Speed = 1;

            yield return Wait();

            Assert.IsEmpty(Find("too fast"));
        }

        [UnityTest]
        public IEnumerator OneMemberCanGiveSeveralMessages()
        {
            Target.Names = new[] { "a", "b" };

            yield return Show(Target);

            Assert.AreEqual(HelpBoxMessageType.Warning, Find("name a").Single().messageType);
            Assert.AreEqual(1, Find("name b").Length);
        }

        [UnityTest]
        public IEnumerator NestedClassesUseTheirOwnMembers()
        {
            yield return Show(Target);

            Assert.AreEqual(1, Find("nested class 5").Length);
            Assert.AreEqual(1, Find("nested member 5").Length);
        }

        [UnityTest]
        public IEnumerator SeveralObjectsDontRepeatTheSameMessage()
        {
            Target.Speed = 200;
            Other.Speed = 200;

            yield return Show(Target, Other);

            Assert.AreEqual(1, Find("too fast").Length);

            Other.Speed = 300;

            yield return Wait();

            Assert.AreEqual(2, Find("too fast").Length);
        }

        [UnityTest]
        public IEnumerator MistakesAndFailuresAreShown()
        {
            // Only once each, even though it is read all the time
            LogAssert.Expect(LogType.Exception, new Regex("called 'Nope'"));
            LogAssert.Expect(LogType.Exception, new Regex("is a Int32"));
            LogAssert.Expect(LogType.Exception, new Regex("on purpose"));

            yield return Show(Target.gameObject.AddComponent<WrongMessageComponent>());
            yield return Wait(1);

            Assert.AreEqual(1, Find("called 'Nope'").Length);
            Assert.AreEqual(1, Find("is a Int32").Length);
            Assert.AreEqual(1, Find("'Fail' failed: on purpose").Length);
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest]
        public IEnumerator WorksOnRuntimeMembers()
        {
            yield return Show(Target);

            Assert.Less(IndexOf(Find("about runtime").Single()), IndexOf(View.Q("Runtime")));
            Assert.AreEqual(1, Find("runtime is 0").Length);

            Target.Runtime = 7;

            yield return Wait();

            Assert.AreEqual(1, Find("runtime is 7").Length);
        }
    }
}
