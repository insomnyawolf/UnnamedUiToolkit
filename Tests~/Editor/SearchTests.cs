using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace UnnamedUiToolkit.Tests
{
    public class SearchTests
    {
        private const int NothingChosen = -1;

        private class Window : EditorWindow { }

        private Window Host;
        private SearchView Search;
        private int ChosenIndex;
        private bool IsCancelled;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            var options = new List<SearchOption>
            {
                new("Hips", "Body", isSuggested: true),
                new("Chest_Big", "Body"),
                new("Chest_Small", "Body"),
                new("Long", "Hair"),
            };

            ChosenIndex = NothingChosen;
            IsCancelled = false;
            Search = new SearchView(options);
            Search.Chosen += index => ChosenIndex = index;
            Search.Cancelled += () => IsCancelled = true;

            Host = ScriptableObject.CreateInstance<Window>();
            Host.position = new Rect(50, 50, 300, 300);
            Host.Show();
            Host.rootVisualElement.Add(Search);

            yield return Wait();
        }

        [TearDown]
        public void TearDown() => Host.Close();

        private static IEnumerator Wait(double seconds = 0.3)
        {
            var end = EditorApplication.timeSinceStartup + seconds;

            while (EditorApplication.timeSinceStartup < end)
            {
                yield return null;
            }
        }

        private IEnumerator Write(string text)
        {
            Search.Q<ToolbarSearchField>().value = text;

            yield return Wait();
        }

        private void Press(KeyCode keyCode)
        {
            var field = Search.Q<ToolbarSearchField>();

            using var press = KeyDownEvent.GetPooled('\0', keyCode, EventModifiers.None);

            press.target = field;
            field.SendEvent(press);
        }

        private int SelectedIndex => Search.Q<ListView>().selectedIndex;

        private int ShownCount => Search.Q<ListView>().itemsSource.Count;

        [Test]
        public void StartsWithTheFirstOne()
        {
            Assert.AreEqual(0, SelectedIndex);

            Press(KeyCode.Return);

            Assert.AreEqual(0, ChosenIndex);
        }

        [Test]
        public void ArrowKeysStopAtBothEnds()
        {
            Press(KeyCode.UpArrow);

            Assert.AreEqual(0, SelectedIndex);

            for (var press = 0; press < 10; press++)
            {
                Press(KeyCode.DownArrow);
            }

            Assert.AreEqual(3, SelectedIndex);

            Press(KeyCode.Return);

            Assert.AreEqual(3, ChosenIndex);
        }

        [UnityTest]
        public IEnumerator GivesThePositionInTheWholeList()
        {
            yield return Write("small");

            Assert.AreEqual(1, ShownCount);

            Press(KeyCode.Return);

            Assert.AreEqual(2, ChosenIndex);
        }

        [UnityTest]
        public IEnumerator SearchesEveryWordInBothTexts()
        {
            yield return Write("body chest");

            Assert.AreEqual(2, ShownCount);

            yield return Write("hair");

            Assert.AreEqual(1, ShownCount);
        }

        [UnityTest]
        public IEnumerator NothingIsChosenWithoutResults()
        {
            yield return Write("knee");

            Press(KeyCode.DownArrow);
            Press(KeyCode.Return);

            Assert.AreEqual(NothingChosen, ChosenIndex);

            yield return Write("");

            Press(KeyCode.Return);

            Assert.AreEqual(0, ChosenIndex);
        }

        [Test]
        public void EscapeOnlyCancels()
        {
            Press(KeyCode.Escape);

            Assert.IsTrue(IsCancelled);
            Assert.AreEqual(NothingChosen, ChosenIndex);
        }

        [Test]
        public void OnlySuggestedOnesStandOut()
        {
            var texts = Search.Query<Label>().ToList();
            var suggested = texts.First(label => label.text == "Hips");
            var other = texts.First(label => label.text == "Chest_Big");

            Assert.AreEqual(FontStyle.Bold, suggested.resolvedStyle.unityFontStyleAndWeight);
            Assert.AreEqual(FontStyle.Normal, other.resolvedStyle.unityFontStyleAndWeight);
        }

        [Test]
        public void ClickingChooses()
        {
            var row = Search.Query<Label>().ToList().First(label => label.text == "Long").parent;

            using var click = ClickEvent.GetPooled();

            click.target = row;
            row.SendEvent(click);

            Assert.AreEqual(3, ChosenIndex);
        }
    }
}
