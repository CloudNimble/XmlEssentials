using System;
using System.IO;

namespace CloudNimble.XmlEssentials.Tests
{

    /// <summary>
    /// Locates the source tree from a test host's output directory.
    /// </summary>
    internal static class TestSrc
    {

        #region Public Methods

        /// <summary>
        /// Walks up from the folder the tests run in to the folder that holds the runtime project.
        /// </summary>
        /// <returns>The path of the folder that holds <c>Directory.Build.props</c> and the projects.</returns>
        /// <exception cref="InvalidOperationException">No ancestor of the test output directory contains the runtime project.</exception>
        internal static string Find()
        {
            for (var directory = new DirectoryInfo(AppContext.BaseDirectory); directory is not null; directory = directory.Parent)
            {
                if (File.Exists(Path.Combine(directory.FullName, "CloudNimble.XmlEssentials", "CloudNimble.XmlEssentials.csproj")))
                {
                    return directory.FullName;
                }
            }

            throw new InvalidOperationException("Could not find the source folder from " + AppContext.BaseDirectory);
        }

        #endregion

    }

}
