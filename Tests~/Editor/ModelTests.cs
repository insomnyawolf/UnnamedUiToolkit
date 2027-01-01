using System.Linq;
using NUnit.Framework;

namespace UnnamedUiToolkit.Tests
{
    public class ModelTests
    {
        [Test]
        public void KeepsDeclarationOrder()
        {
            var names = TypeModel.For(typeof(OrderSample)).Members.Select(member => member.Name);

            Assert.AreEqual(new[] { "Zero", "first", "Second", "Third", "Fourth", "fifth" }, names);
        }

        [Test]
        public void IncludesPrivateFieldsOfBaseTypes()
        {
            Assert.AreEqual("BasePrivate", TypeModel.For(typeof(TestComponent)).Members[0].Name);
        }

        [Test]
        public void ReportsMistakesInsteadOfThrowing()
        {
            var model = TypeModel.For(typeof(HostileSample));

            StringAssert.Contains("Typo", model.Members.Single(member => member.Name == "BadCallback").Errors.Single());
            StringAssert.Contains("parameters", model.Members.Single(member => member.Name == "WithParameter").Errors.Single());
            StringAssert.Contains("SetOnly", model.Errors.Single());
            Assert.IsFalse(model.Members.Any(member => member.Name == "Private"));
        }
    }
}
