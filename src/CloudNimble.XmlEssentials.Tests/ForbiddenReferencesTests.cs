using System;
using System.IO;
using System.Linq;
using System.Reflection;
using FluentAssertions;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CloudNimble.XmlEssentials.Tests
{

    /// <summary>
    /// Guards the runtime assembly and the unit tests against BCL XML references.
    /// </summary>
    [TestClass]
    public class ForbiddenReferencesTests
    {

        #region Public Methods

        /// <summary>
        /// The runtime assembly must not reference System.Xml* or System.Private.Xml.
        /// </summary>
        [TestMethod]
        public void RuntimeAssembly_DoesNotReferenceBclXml()
        {
            var path = Path.Combine(AppContext.BaseDirectory, "CloudNimble.XmlEssentials.dll");
            File.Exists(path).Should().BeTrue(because: path);

            var runtime = Assembly.LoadFrom(path);
            runtime.GetName().Name.Should().Be("CloudNimble.XmlEssentials");

            var names = runtime.GetReferencedAssemblies().Select(static a => a.Name!);
            names.Where(static n => n.StartsWith("System.Xml", StringComparison.Ordinal) || n is "System.Private.Xml").Should().BeEmpty();
        }

        /// <summary>
        /// The unit tests must not use BCL XML either: an expected value parsed by it would hide a defect both share.
        /// The only references allowed are the two <see cref="FixtureBaselines"/> needs.
        /// </summary>
        /// <remarks>
        /// <see cref="FixtureBaselines"/> uses <c>System.Xml.XmlReader</c> and <c>System.Xml.Linq</c> with the
        /// repository owner's explicit permission, as a one-time override of the rule, to write the fixture baselines
        /// when baselines are generated. They come from <c>System.Xml.ReaderWriter</c> and <c>System.Xml.XDocument</c>.
        /// That permission covers
        /// those two baseline generators only. It does not allow BCL XML anywhere else in the tests, and a change to
        /// the expected list below needs the same explicit permission.
        /// </remarks>
        [TestMethod]
        public void TestAssembly_ReferencesBclXml_OnlyForTheFixtureBaselines()
        {
            var names = typeof(ForbiddenReferencesTests).Assembly.GetReferencedAssemblies().Select(static a => a.Name!);
            names.Where(static n => n.StartsWith("System.Xml", StringComparison.Ordinal) || n is "System.Private.Xml").Should().BeEquivalentTo("System.Xml.ReaderWriter", "System.Xml.XDocument");
        }

        #endregion

    }

}
