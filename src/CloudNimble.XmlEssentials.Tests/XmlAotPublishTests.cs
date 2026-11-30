// CloudNimble.XmlEssentials.Tests.Aot targets net11.0, so this test exists only in the net11.0 build of the tests.
#if NET11_0
using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using FluentAssertions;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace CloudNimble.XmlEssentials.Tests
{

    /// <summary>
    /// Publishes <c>CloudNimble.XmlEssentials.Tests.Aot</c> as Native AOT, runs the native executable, and
    /// asserts the exact Person XML, Order XML, and success line.
    /// </summary>
    [TestClass]
    [DoNotParallelize]
    public class XmlAotPublishTests
    {

        #region Public Methods

        [TestMethod]
        [Timeout(600000)]
        public void NativeAotSmoke_PublishesRunsAndPrintsTheExactSuccessLine()
        {
            var src = TestSrc.Find();
            var configuration = typeof(XmlAotPublishTests).Assembly.GetCustomAttribute<AssemblyConfigurationAttribute>()?.Configuration
                ?? "Release";
            var rid = RuntimeInformation.RuntimeIdentifier;
            var csproj = Path.Combine(src, "CloudNimble.XmlEssentials.Tests.Aot", "CloudNimble.XmlEssentials.Tests.Aot.csproj");
            File.Exists(csproj).Should().BeTrue();

            var publish = CoverageChildProcess.Run(
                "dotnet",
                "publish \"" + csproj + "\" -c " + configuration + " -r " + rid + " --disable-build-servers",
                src,
                600000);
            publish.ExitCode.Should().Be(0, publish.StandardOutput + Environment.NewLine + publish.StandardError);

            // The compiler and the native compiler report what is unsafe to trim or to compile ahead of time as
            // IL warnings. The build treats warnings as errors, and this says the same thing in the open: none.
            (publish.StandardOutput + Environment.NewLine + publish.StandardError)
                .Split('\n')
                .Where(static line => line.Contains(" IL2", StringComparison.Ordinal) || line.Contains(" IL3", StringComparison.Ordinal))
                .Should().BeEmpty();

            // A native executable has the platform's name for one, and nothing beside it is managed code or the
            // runtime that would run managed code.
            var publishDirectory = Path.Combine(src, "CloudNimble.XmlEssentials.Tests.Aot", "bin", configuration, "net11.0", rid, "publish");
            var (executable, runtimeLibrary) = OperatingSystem.IsWindows() ? (".exe", "coreclr.dll")
                : OperatingSystem.IsMacOS() ? ("", "libcoreclr.dylib")
                : ("", "libcoreclr.so");
            var exe = Path.Combine(publishDirectory, "CloudNimble.XmlEssentials.Tests.Aot" + executable);
            File.Exists(exe).Should().BeTrue();
            File.Exists(Path.Combine(publishDirectory, "CloudNimble.XmlEssentials.Tests.Aot.dll")).Should().BeFalse();
            File.Exists(Path.Combine(publishDirectory, runtimeLibrary)).Should().BeFalse();

            var smoke = CoverageChildProcess.Run(exe, "", publishDirectory, 60000);
            smoke.ExitCode.Should().Be(0, smoke.StandardOutput + Environment.NewLine + smoke.StandardError);
            smoke.StandardError.Should().Be("");
            smoke.StandardOutput.Should().Be(
                "<Person><Age>36</Age><Name>Ada</Name></Person>" + Environment.NewLine
                + "<Order xmlns=\"urn:order\" currency=\"USD\"><Id>A-1</Id><Status>Open</Status><Qty>2</Qty><Line><Sku>sku</Sku><Qty>1</Qty></Line></Order>" + Environment.NewLine
                + "<Inventory><Any>5</Any><Codes>1</Codes><Codes>2</Codes><Counts><bolts>40</bolts></Counts><Notes>n</Notes><Pending>7</Pending><Pending>8</Pending><Raw><part id=\"9\"/></Raw><Sizes>3</Sizes><Tags>new</Tags></Inventory>" + Environment.NewLine
                + "XmlEssentials AOT smoke passed." + Environment.NewLine);
        }

        #endregion

    }

}
#endif
