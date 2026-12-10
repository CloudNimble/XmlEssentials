using System;
using System.Diagnostics;
using System.Linq;
using System.Text;

namespace CloudNimble.XmlEssentials.Tests
{

    /// <summary>
    /// Starts a child process without the coverage profiler the test host inherited.
    /// </summary>
    internal static class CoverageChildProcess
    {

        #region Public Methods

        /// <summary>
        /// Returns whether <paramref name="name"/> is an environment variable that attaches a .NET profiler, or that
        /// joins a process to the code coverage session of <c>Microsoft.Testing.Extensions.CodeCoverage</c>.
        /// </summary>
        /// <param name="name">The name of the environment variable.</param>
        /// <returns><see langword="true"/> when a child process must not inherit the variable.</returns>
        internal static bool IsCoverageVariable(string name)
        {
            return name.StartsWith("CORECLR_ENABLE_PROFILING", StringComparison.OrdinalIgnoreCase)
                || name.StartsWith("CORECLR_PROFILER", StringComparison.OrdinalIgnoreCase)
                || name.StartsWith("CODE_COVERAGE_", StringComparison.OrdinalIgnoreCase)
                || name.StartsWith("MicrosoftInstrumentationEngine_", StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>
        /// Runs <paramref name="fileName"/> and captures stdout, stderr, and the exit code.
        /// </summary>
        /// <param name="fileName">The executable.</param>
        /// <param name="arguments">The arguments.</param>
        /// <param name="workingDirectory">The working directory.</param>
        /// <param name="timeoutMs">How long to wait.</param>
        /// <returns>The captured result.</returns>
        /// <exception cref="TimeoutException"><paramref name="fileName"/> did not exit within <paramref name="timeoutMs"/> milliseconds.</exception>
        internal static (int ExitCode, string StandardOutput, string StandardError) Run(
            string fileName,
            string arguments,
            string workingDirectory,
            int timeoutMs)
        {
            var stdout = new StringBuilder();
            var stderr = new StringBuilder();
            using var process = new Process();
            process.StartInfo = new ProcessStartInfo
            {
                FileName = fileName,
                Arguments = arguments,
                WorkingDirectory = workingDirectory,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true,
            };

            // Under --coverage the test host is profiled, and a child would inherit the profiler and the coverage
            // session: every .NET process it starts (MSBuild, the compiler, the program) would report into the
            // test host's report, in place of the tests. The child runs as it would outside the test host.
            foreach (var name in process.StartInfo.Environment.Keys.Where(IsCoverageVariable).ToArray())
            {
                process.StartInfo.Environment.Remove(name);
            }

            process.OutputDataReceived += (_, e) =>
            {
                if (e.Data is not null)
                {
                    stdout.AppendLine(e.Data);
                }
            };
            process.ErrorDataReceived += (_, e) =>
            {
                if (e.Data is not null)
                {
                    stderr.AppendLine(e.Data);
                }
            };
            process.Start();
            process.BeginOutputReadLine();
            process.BeginErrorReadLine();
            if (!process.WaitForExit(timeoutMs))
            {
                process.Kill(entireProcessTree: true);
                throw new TimeoutException(fileName + " " + arguments + " did not exit within " + timeoutMs + " ms.");
            }

            process.WaitForExit();
            return (process.ExitCode, stdout.ToString(), stderr.ToString());
        }

        #endregion

    }

}
