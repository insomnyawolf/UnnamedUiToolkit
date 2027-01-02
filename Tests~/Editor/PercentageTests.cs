using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace UnnamedUiToolkit.Tests
{
    public class PercentageTests
    {
        private class Window : EditorWindow { }

        private PercentageComponent Target;
        private PercentageComponent Other;
        private Window Host;
        private ToolkitView View;

        private Slider Slider => View.Q("Strength").Q<Slider>();
        private DoubleField Number => NumberOf("Strength");

        private PercentageField<T> Field<T>(string member) => View.Q<PercentageField<T>>(member);

        private DoubleField NumberOf(string member) => View.Q(member).Query<DoubleField>().ToList().Single();

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            Target = new GameObject().AddComponent<PercentageComponent>();
            Other = new GameObject().AddComponent<PercentageComponent>();
            Host = ScriptableObject.CreateInstance<Window>();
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

        private static IEnumerator Wait(double seconds = 0.35)
        {
            var end = EditorApplication.timeSinceStartup + seconds;

            while (EditorApplication.timeSinceStartup < end)
            {
                yield return null;
            }
        }

        [UnityTest]
        public IEnumerator ShowsThePercentageAndSavesTheValue()
        {
            Assert.AreEqual(100, Number.value);
            Assert.AreEqual("Strength", Field<float>("Strength").label);
            Assert.AreEqual("tip", Field<float>("Strength").tooltip);

            Number.value = 150;

            yield return Wait();

            Assert.AreEqual(1.5f, Target.Strength);
            Assert.AreEqual(1.5f, Slider.value);
            Assert.AreEqual(1, Target.ChangeCount);

            Slider.value = 0.75f;

            yield return Wait();

            Assert.AreEqual(0.75f, Target.Strength);
            Assert.AreEqual(75, Number.value);
            Assert.AreEqual(2, Target.ChangeCount);
        }

        [UnityTest]
        public IEnumerator NumbersOutsideAreLimited()
        {
            Number.value = 900;

            yield return Wait();

            Assert.AreEqual(2, Target.Strength);
            Assert.AreEqual(200, Number.value);

            // The same value again, so the slider doesn't change
            Number.value = 900;

            yield return Wait();

            Assert.AreEqual(200, Number.value);
        }

        [UnityTest]
        public IEnumerator FollowsUndoAndScripts()
        {
            Number.value = 150;

            yield return Wait();

            Undo.PerformUndo();

            yield return Wait();

            Assert.AreEqual(1, Target.Strength);
            Assert.AreEqual(100, Number.value);

            Target.Strength = 1.25f;

            yield return Wait(1);

            Assert.AreEqual(125, Number.value);
        }

        [UnityTest]
        public IEnumerator OpeningDoesntChangeTheValue()
        {
            Target.Strength = 1.23456f;

            yield return Show(Target);

            Assert.AreEqual(1.23456f, Target.Strength);
            Assert.AreEqual(123.5f, Number.value);
        }

        [UnityTest]
        public IEnumerator SeveralObjectsCanDiffer()
        {
            Other.Strength = 2;

            yield return Show(Target, Other);

            Assert.IsTrue(Number.showMixedValue);
            Assert.AreEqual(1, Target.Strength);
            Assert.AreEqual(2, Other.Strength);

            Number.value = 50;

            yield return Wait();

            Assert.AreEqual(0.5f, Target.Strength);
            Assert.AreEqual(0.5f, Other.Strength);
            Assert.IsFalse(Number.showMixedValue);
        }

        [UnityTest]
        public IEnumerator WorksOnRuntimeMembers()
        {
            var slider = View.Q("Runtime").Q<Slider>();
            var number = NumberOf("Runtime");

            Assert.AreEqual("Runtime", Field<float>("Runtime").label);
            Assert.AreEqual(100, number.value);

            number.value = 150;

            yield return Wait();

            Assert.AreEqual(1.5f, Target.Runtime);
            Assert.AreEqual(1.5f, slider.value);
            Assert.AreEqual(1, Target.ChangeCount);

            slider.value = 0.75f;

            yield return Wait();

            Assert.AreEqual(0.75f, Target.Runtime);
            Assert.AreEqual(75, number.value);

            number.value = 900;

            yield return Wait();

            Assert.AreEqual(2, Target.Runtime);
            Assert.AreEqual(200, number.value);

            Target.Runtime = 1.25f;

            yield return Wait();

            Assert.AreEqual(1.25f, slider.value);
            Assert.AreEqual(125, number.value);
            Assert.AreEqual(25, NumberOf("NotSerialized").value);
        }

        [UnityTest]
        public IEnumerator ComputedValuesAreOnlyShown()
        {
            Assert.IsFalse(View.Q("Computed").enabledSelf);
            Assert.AreEqual(50, NumberOf("Computed").value);

            // Above the maximum: the number still says the truth
            Target.Strength = 3;

            yield return Wait();

            Assert.AreEqual(150, NumberOf("Computed").value);
            Assert.AreEqual(3, Target.Strength);
        }

        [UnityTest]
        public IEnumerator WorksOnThePropertyOfASerializedField()
        {
            NumberOf("Auto").value = 50;

            yield return Wait();

            Assert.AreEqual(0.5f, Target.Auto);

            Undo.PerformUndo();

            yield return Wait();

            Assert.AreEqual(1, Target.Auto);
            Assert.AreEqual(100, NumberOf("Auto").value);
        }

        [UnityTest]
        public IEnumerator KeepsThePlaceWhereItIsWritten()
        {
            var names = TypeModel.For(typeof(PercentageComponent)).Members.Select(member => member.Name).ToList();

            Assert.Less(names.IndexOf("Runtime"), names.IndexOf("Last"));
            Assert.Less(names.IndexOf("Strength"), names.IndexOf("Runtime"));
            yield break;
        }

        [UnityTest]
        public IEnumerator TheParentCanBecomeNull()
        {
            View.Q<Foldout>("Nested").value = true;

            yield return Wait();

            Assert.AreEqual(25, NumberOf("Inside").value);

            // An error in the console would also fail the test
            Target.Nested = null;

            yield return Wait();

            Assert.IsNull(View.Q("Inside"));
        }

        [UnityTest]
        public IEnumerator WorksOnTheElementsOfAList()
        {
            View.Q("Several").Q<Foldout>().value = true;

            yield return Wait();

            var numbers = View.Q("Several").Query<DoubleField>().ToList().Select(number => number.value);

            CollectionAssert.AreEqual(new[] { 25, 50 }, numbers);
        }

        [UnityTest]
        public IEnumerator WorksWithoutTheToolkit()
        {
            var serialized = new SerializedObject(Target);
            var strength = new PropertyField(serialized.FindProperty("Strength"));
            var precise = new PropertyField(serialized.FindProperty("Precise"));
            var whole = new PropertyField(serialized.FindProperty("Whole"));

            Host.rootVisualElement.Add(strength);
            Host.rootVisualElement.Add(precise);
            Host.rootVisualElement.Add(whole);
            Host.rootVisualElement.Bind(serialized);

            yield return Wait();

            Assert.AreEqual(100, strength.Q<DoubleField>().value);
            Assert.AreEqual(25, precise.Q<DoubleField>().value);
            Assert.IsNull(whole.Q<Slider>());
            Assert.IsNotNull(whole.Q<HelpBox>());
        }

        [UnityTest]
        public IEnumerator DoublesKeepTheirPrecision()
        {
            const double Typed = 12.3456789012;
            const double Saved = Typed / 100;

            NumberOf("Precise").value = Typed;
            NumberOf("RuntimePrecise").value = Typed;

            yield return Wait();

            Assert.AreEqual(Saved, Target.Precise);
            Assert.AreEqual(Saved, Target.RuntimePrecise);
            Assert.AreEqual(12.3, NumberOf("Precise").value);

            View.Q("Precise").Q<Slider>().value = 0.75f;

            yield return Wait();

            Assert.AreEqual(0.75, Target.Precise);
            Assert.AreEqual(75, NumberOf("Precise").value);

            Undo.PerformUndo();

            yield return Wait();

            Assert.AreNotEqual(0.75, Target.Precise);
            Assert.AreEqual(Percentages.ToShown(Target.Precise), NumberOf("Precise").value);
        }

        [UnityTest]
        public IEnumerator LinesUpWithRange()
        {
            var ranged = View.Q("Ranged").Q<Slider>();
            var rangedInput = ranged.Q(className: Slider.inputUssClassName);

            Assert.AreEqual(rangedInput.worldBound.x, Slider.worldBound.x, 1);
            Assert.AreEqual(ranged.labelElement.worldBound.x, Field<float>("Strength").labelElement.worldBound.x, 1);
            yield break;
        }

        [UnityTest]
        public IEnumerator ShowsThePrefabMarks()
        {
            const string PrefabPath = "Assets/PercentageTests.prefab";
            const string MarkClass = "unity-binding--prefab-override";

            var prefab = PrefabUtility.SaveAsPrefabAsset(Other.gameObject, PrefabPath);
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab);

            try
            {
                yield return Show(instance.GetComponent<PercentageComponent>());

                Assert.IsFalse(Field<float>("Strength").ClassListContains(MarkClass));

                NumberOf("Strength").value = 150;
                NumberOf("Precise").value = 50;

                yield return Wait(1);

                Assert.IsTrue(Field<float>("Strength").ClassListContains(MarkClass));
                Assert.IsTrue(Field<double>("Precise").ClassListContains(MarkClass));
            }
            finally
            {
                Object.DestroyImmediate(instance);
                AssetDatabase.DeleteAsset(PrefabPath);
            }
        }

        [UnityTest]
        public IEnumerator HasTheContextMenu()
        {
            // Unity leaves the property there when it adds its menu. Opening the menu would wait for a click
            Assert.IsInstanceOf<SerializedProperty>(View.Q("Ranged").Q<Slider>().userData);
            Assert.IsInstanceOf<SerializedProperty>(Field<float>("Strength").userData);
            Assert.IsInstanceOf<SerializedProperty>(Field<double>("Precise").userData);
            yield break;
        }

        [UnityTest]
        public IEnumerator OtherTypesShowTheMistake()
        {
            foreach (var name in new[] { "Whole", "RuntimeWhole" })
            {
                var box = View.Q(name) as HelpBox;

                Assert.IsNotNull(box, name);
                StringAssert.Contains("only works on float", box.text);
            }

            yield break;
        }
    }
}
