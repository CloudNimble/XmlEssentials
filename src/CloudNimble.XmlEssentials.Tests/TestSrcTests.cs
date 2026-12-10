using System.IO;
using FluentAssertions;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CloudNimble.XmlEssentials.Tests
{

    /// <summary>
    /// Shared test-host helpers: the source tree is found from the output directory, and coverage profiler
    /// variables are the ones a child process must not inherit.
    /// </summary>
    [TestClass]
    public class TestSrcTests
    {

        #region Public Methods

        [TestMethod]
        public void CoverageChildProcess_IsCoverageVariable_NamesTheProfilerAndSessionVariables()
        {
            CoverageChildProcess.IsCoverageVariable("CORECLR_ENABLE_PROFILING").Should().BeTrue();
            CoverageChildProcess.IsCoverageVariable("CORECLR_PROFILER").Should().BeTrue();
            CoverageChildProcess.IsCoverageVariable("CORECLR_PROFILER_PATH").Should().BeTrue();
            CoverageChildProcess.IsCoverageVariable("CODE_COVERAGE_SESSION").Should().BeTrue();
            CoverageChildProcess.IsCoverageVariable("MicrosoftInstrumentationEngine_Session").Should().BeTrue();
            CoverageChildProcess.IsCoverageVariable("PATH").Should().BeFalse();
            CoverageChildProcess.IsCoverageVariable("DOTNET_ROOT").Should().BeFalse();
        }

        [TestMethod]
        public void TestSrc_Find_ReturnsTheFolderThatHoldsTheRuntimeProject()
        {
            File.Exists(Path.Combine(TestSrc.Find(), "CloudNimble.XmlEssentials", "CloudNimble.XmlEssentials.csproj")).Should().BeTrue();
        }

        #endregion

    }

}
