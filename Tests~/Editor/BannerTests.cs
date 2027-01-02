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
    public class DesignedBannerDrawer : BannerDrawer<DesignedBannerAttribute>
    {
        protected override VisualElement Create(DesignedBannerAttribute banner, DrawContext context)
        {
            return banner.StartsFromDefault ? base.Create(banner, context) : new Button { text = banner.Title };
        }
    }

    public class BannerTests
    {
        private class Window : EditorWindow { }

        private GameObject Object;
        private Window Host;

        private VisualElement Content => Host.rootVisualElement;

        [SetUp]
        public void SetUp()
        {
            Object = new GameObject();
            Host = ScriptableObject.CreateInstance<Window>();
            Host.position = new Rect(50, 50, 400, 300);
            Host.Show();
        }

        [TearDown]
        public void TearDown()
        {
            Host.Close();
            UnityEngine.Object.DestroyImmediate(Object);
        }

        private IEnumerator Show<T>() where T : Component
        {
            Content.Add(new InspectorElement(new SerializedObject(Object.AddComponent<T>())));

            var end = EditorApplication.timeSinceStartup + 0.5;

            while (EditorApplication.timeSinceStartup < end)
            {
                yield return null;
            }
        }

        [UnityTest]
        public IEnumerator ShowsItsTextsAndColors()
        {
            yield return Show<BannerComponent>();

            var banner = Content.Q<BannerView>();

            Assert.AreEqual("My title", banner.Q<Label>("title").text);
            Assert.AreEqual("My description", banner.Q<Label>("description").text);
            Assert.AreEqual(Color.red, banner.style.backgroundColor.value);
            Assert.AreEqual(Color.blue, banner.Q<Label>("title").style.color.value);
            Assert.IsNull(banner.Q("icon"));
        }

        [UnityTest]
        public IEnumerator TheTagIsAtTheRightOfTheTitle()
        {
            yield return Show<BannerComponent>();

            var banner = Content.Q<BannerView>();
            var tag = banner.Q<Label>("tag");
            var title = banner.Q<Label>("title");

            Assert.AreEqual("My package", tag.text);
            Assert.AreEqual(title.worldBound.center.y, tag.worldBound.center.y, 2);
            Assert.AreEqual(banner.worldBound.xMax, tag.worldBound.xMax, 20);
        }

        [UnityTest]
        public IEnumerator TheTagFitsInANarrowInspector()
        {
            Content.style.width = 220;

            yield return Show<LongBannerComponent>();

            var banner = Content.Q<BannerView>();
            var tag = banner.Q<Label>("tag");
            var title = banner.Q<Label>("title");

            Assert.LessOrEqual(title.worldBound.xMax, tag.worldBound.xMin);
            Assert.LessOrEqual(tag.worldBound.xMax, banner.worldBound.xMax);
            Assert.Greater(title.worldBound.height, tag.worldBound.height * 2, "The title has to wrap");
        }

        [UnityTest]
        public IEnumerator ThereIsNoTagByDefault()
        {
            yield return Show<ShortBannerComponent>();

            Assert.IsNull(Content.Q<BannerView>().Q("tag"));
        }

        [UnityTest]
        public IEnumerator IsAlwaysOnTop()
        {
            yield return Show<ShortBannerComponent>();

            var banner = Content.Q<BannerView>();
            var message = Content.Query<HelpBox>().ToList().Single();

            Assert.LessOrEqual(banner.worldBound.yMax, message.worldBound.yMin);
        }

        [UnityTest]
        public IEnumerator IsAsWideAsTheInspector()
        {
            yield return Show<BannerComponent>();

            var banner = Content.Q<BannerView>().worldBound;
            var inspector = Content.Q<InspectorElement>().worldBound;

            Assert.AreEqual(inspector.xMin, banner.xMin, 1);
            Assert.AreEqual(inspector.xMax, banner.xMax, 1);
        }

        [UnityTest]
        public IEnumerator InheritedBannersCanHaveAnotherDesign()
        {
            yield return Show<DesignedBannerComponent>();

            Assert.IsNull(Content.Q<BannerView>());
            Assert.AreEqual("Designed", Content.Q<Button>().text);
            Assert.AreEqual(Content.Q<InspectorElement>().worldBound.width, Content.Q<Button>().parent.worldBound.width, 1);
        }

        [UnityTest]
        public IEnumerator MistakesAreShown()
        {
            LogAssert.Expect(LogType.Exception, new Regex("There is no image at 'Assets/Nope.png'"));

            yield return Show<WrongBannerComponent>();

            Assert.IsTrue(Content.Query<HelpBox>().ToList().Any(box => box.text.Contains("no image at 'Assets/Nope.png'")));
            Assert.IsNotNull(Content.Q("Value"), "The rest still has to work");
        }
    }
}
